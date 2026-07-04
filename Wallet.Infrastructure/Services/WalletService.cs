using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wallet.Application.Common;
using Wallet.Application.DTOs.Wallets;
using Wallet.Application.Interfaces;
using Wallet.Domain.Entities;
using Wallet.Domain.Enums;
using Wallet.Infrastructure.Identity;

namespace Wallet.Infrastructure.Services;

public class WalletService : IWalletService
{
    private readonly IApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPaymentGateway _paymentGateway;

    // Business rules — move to configuration/appsettings later if they need to change per-environment.
    private const decimal DailyTransferLimit = 10000m;
    private const int MaxConcurrencyRetries = 3;

    public WalletService(
        IApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IPaymentGateway paymentGateway)
    {
        _db = db;
        _userManager = userManager;
        _paymentGateway = paymentGateway;
    }

    public async Task<Result<WalletResponse>> GetMyWalletAsync(Guid userId)
    {
        var wallet = await _db.Wallets.AsNoTracking().FirstOrDefaultAsync(w => w.UserId == userId);
        if (wallet is null)
            return Result<WalletResponse>.Failure("Wallet not found.", "WALLET_NOT_FOUND");

        return Result<WalletResponse>.Success(new WalletResponse(
            wallet.Id, wallet.Balance, wallet.Currency, wallet.Status.ToString()));
    }

    public async Task<Result<decimal>> GetBalanceAsync(Guid userId)
    {
        var wallet = await _db.Wallets.AsNoTracking().FirstOrDefaultAsync(w => w.UserId == userId);
        if (wallet is null)
            return Result<decimal>.Failure("Wallet not found.", "WALLET_NOT_FOUND");

        return Result<decimal>.Success(wallet.Balance);
    }

    public async Task<Result<RechargeResponse>> RechargeAsync(Guid userId, RechargeRequestDto request)
    {
        if (request.Amount <= 0)
            return Result<RechargeResponse>.Failure("Amount must be greater than zero.", "INVALID_AMOUNT");

        // Idempotency: if this key was already processed, return the original result
        // instead of charging the user twice for a duplicated client request.
        var existing = await _db.RechargeRequests
            .FirstOrDefaultAsync(r => r.IdempotencyKey == request.IdempotencyKey);

        if (existing is not null)
        {
            var existingWallet = await _db.Wallets.FirstAsync(w => w.Id == existing.WalletId);
            return Result<RechargeResponse>.Success(new RechargeResponse(
                existing.Id, existing.Amount, existing.Status.ToString(), existingWallet.Balance));
        }

        var wallet = await _db.Wallets.FirstOrDefaultAsync(w => w.UserId == userId);
        if (wallet is null)
            return Result<RechargeResponse>.Failure("Wallet not found.", "WALLET_NOT_FOUND");

        if (wallet.Status != WalletStatus.Active)
            return Result<RechargeResponse>.Failure("Wallet is not active.", "WALLET_NOT_ACTIVE");

        await using var transaction = await _db.BeginTransactionAsync();

        var rechargeRequest = new RechargeRequest
        {
            WalletId = wallet.Id,
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            Status = RechargeStatus.Pending,
            IdempotencyKey = request.IdempotencyKey
        };
        _db.RechargeRequests.Add(rechargeRequest);
        await _db.SaveChangesAsync();

        var gatewayResult = await _paymentGateway.ChargeAsync(request.Amount, wallet.Currency);

        if (!gatewayResult.Success)
        {
            rechargeRequest.Status = RechargeStatus.Failed;
            rechargeRequest.FailureReason = gatewayResult.FailureReason;
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return Result<RechargeResponse>.Failure(
                gatewayResult.FailureReason ?? "Payment failed.", "PAYMENT_FAILED");
        }

        rechargeRequest.Status = RechargeStatus.Completed;
        rechargeRequest.GatewayReference = gatewayResult.GatewayReference;
        wallet.Balance += request.Amount;

        _db.WalletTransactions.Add(new WalletTransaction
        {
            ReceiverWalletId = wallet.Id,
            Amount = request.Amount,
            TransactionType = TransactionType.Recharge,
            Status = TransactionStatus.Completed,
            Reference = GenerateReference("RCH"),
            IdempotencyKey = request.IdempotencyKey
        });

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Result<RechargeResponse>.Success(new RechargeResponse(
            rechargeRequest.Id, request.Amount, rechargeRequest.Status.ToString(), wallet.Balance));
    }

    public async Task<Result<TransferResponse>> TransferAsync(Guid userId, TransferRequestDto request)
    {
        if (request.Amount <= 0)
            return Result<TransferResponse>.Failure("Amount must be greater than zero.", "INVALID_AMOUNT");

        // Idempotency check first — cheapest possible short-circuit.
        var existingTx = await _db.WalletTransactions
            .FirstOrDefaultAsync(t => t.IdempotencyKey == request.IdempotencyKey);

        if (existingTx is not null)
        {
            var senderW = await _db.Wallets.FirstAsync(w => w.Id == existingTx.SenderWalletId);
            return Result<TransferResponse>.Success(new TransferResponse(
                existingTx.Id, existingTx.Reference, existingTx.Amount, existingTx.Fee,
                existingTx.Status.ToString(), senderW.Balance));
        }

        var receiverUser = await _userManager.FindByEmailAsync(request.ReceiverEmail);
        if (receiverUser is null)
            return Result<TransferResponse>.Failure("Receiver not found.", "RECEIVER_NOT_FOUND");

        if (receiverUser.Id == userId)
            return Result<TransferResponse>.Failure("You cannot transfer to yourself.", "SELF_TRANSFER");

        // Retry loop for optimistic concurrency: if another request modified the
        // sender's wallet between our read and our save, reload and try again
        // rather than corrupting the balance or failing the user's request outright.
        for (var attempt = 1; attempt <= MaxConcurrencyRetries; attempt++)
        {
            var result = await TryExecuteTransferAsync(userId, receiverUser.Id, request);

            if (result.IsConcurrencyConflict && attempt < MaxConcurrencyRetries)
                continue;

            return result.Response;
        }

        return Result<TransferResponse>.Failure(
            "The wallet is busy, please try again.", "CONCURRENCY_CONFLICT");
    }

    private async Task<(Result<TransferResponse> Response, bool IsConcurrencyConflict)> TryExecuteTransferAsync(
        Guid senderUserId, Guid receiverUserId, TransferRequestDto request)
    {
        var senderWallet = await _db.Wallets.FirstOrDefaultAsync(w => w.UserId == senderUserId);
        var receiverWallet = await _db.Wallets.FirstOrDefaultAsync(w => w.UserId == receiverUserId);

        if (senderWallet is null || receiverWallet is null)
            return (Result<TransferResponse>.Failure("Wallet not found.", "WALLET_NOT_FOUND"), false);

        if (senderWallet.Status != WalletStatus.Active)
            return (Result<TransferResponse>.Failure("Your wallet is frozen or closed.", "WALLET_NOT_ACTIVE"), false);

        if (receiverWallet.Status != WalletStatus.Active)
            return (Result<TransferResponse>.Failure("Receiver's wallet is not active.", "RECEIVER_WALLET_NOT_ACTIVE"), false);

        if (senderWallet.Balance < request.Amount)
            return (Result<TransferResponse>.Failure("Insufficient balance.", "INSUFFICIENT_BALANCE"), false);

        var todayStart = DateTime.UtcNow.Date;
        var todayTotal = await _db.WalletTransactions
            .Where(t => t.SenderWalletId == senderWallet.Id
                        && t.TransactionType == TransactionType.Transfer
                        && t.Status == TransactionStatus.Completed
                        && t.CreatedAt >= todayStart)
            .SumAsync(t => (decimal?)t.Amount) ?? 0m;

        if (todayTotal + request.Amount > DailyTransferLimit)
            return (Result<TransferResponse>.Failure(
                $"Daily transfer limit of {DailyTransferLimit:N0} exceeded.", "DAILY_LIMIT_EXCEEDED"), false);

        await using var dbTransaction = await _db.BeginTransactionAsync();

        try
        {
            senderWallet.Balance -= request.Amount;
            receiverWallet.Balance += request.Amount;

            var walletTransaction = new WalletTransaction
            {
                SenderWalletId = senderWallet.Id,
                ReceiverWalletId = receiverWallet.Id,
                Amount = request.Amount,
                Fee = 0m,
                TransactionType = TransactionType.Transfer,
                Status = TransactionStatus.Completed,
                Reference = GenerateReference("TRF"),
                IdempotencyKey = request.IdempotencyKey,
                Notes = request.Notes
            };
            _db.WalletTransactions.Add(walletTransaction);

            // Both balance updates and the transaction record are saved together.
            // If either wallet was modified concurrently, SaveChanges throws
            // DbUpdateConcurrencyException here and nothing is committed.
            await _db.SaveChangesAsync();
            await dbTransaction.CommitAsync();

            return (Result<TransferResponse>.Success(new TransferResponse(
                walletTransaction.Id, walletTransaction.Reference, request.Amount, 0m,
                walletTransaction.Status.ToString(), senderWallet.Balance)), false);
        }
        catch (DbUpdateConcurrencyException)
        {
            await dbTransaction.RollbackAsync();
            return (Result<TransferResponse>.Failure("Concurrency conflict, retrying.", "CONCURRENCY_CONFLICT"), true);
        }
    }

    public async Task<Result<PagedResult<TransactionHistoryItem>>> GetHistoryAsync(
        Guid userId, int pageNumber, int pageSize)
    {
        var wallet = await _db.Wallets.AsNoTracking().FirstOrDefaultAsync(w => w.UserId == userId);
        if (wallet is null)
            return Result<PagedResult<TransactionHistoryItem>>.Failure("Wallet not found.", "WALLET_NOT_FOUND");

        pageNumber = pageNumber < 1 ? 1 : pageNumber;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = _db.WalletTransactions.AsNoTracking()
            .Where(t => t.SenderWalletId == wallet.Id || t.ReceiverWalletId == wallet.Id)
            .OrderByDescending(t => t.CreatedAt);

        var totalCount = await query.CountAsync();

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TransactionHistoryItem(
                t.Id,
                t.Reference,
                t.TransactionType.ToString(),
                t.Amount,
                t.Fee,
                t.Status.ToString(),
                t.ReceiverWalletId == wallet.Id ? "In" : "Out",
                t.CreatedAt,
                null))
            .ToListAsync();

        return Result<PagedResult<TransactionHistoryItem>>.Success(
            new PagedResult<TransactionHistoryItem>(items, totalCount, pageNumber, pageSize));
    }

    private static string GenerateReference(string prefix) =>
        $"{prefix}-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";
}
