using Wallet.Application.Common;
using Wallet.Application.DTOs.Wallets;

namespace Wallet.Application.Interfaces;

public interface IWalletService
{
    Task<Result<WalletResponse>> GetMyWalletAsync(Guid userId);
    Task<Result<decimal>> GetBalanceAsync(Guid userId);
    Task<Result<RechargeResponse>> RechargeAsync(Guid userId, RechargeRequestDto request);
    Task<Result<TransferResponse>> TransferAsync(Guid userId, TransferRequestDto request);
    Task<Result<PagedResult<TransactionHistoryItem>>> GetHistoryAsync(Guid userId, int pageNumber, int pageSize);
}
