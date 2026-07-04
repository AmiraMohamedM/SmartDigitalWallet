namespace Wallet.Application.DTOs.Wallets;

public record WalletResponse(
    Guid Id,
    decimal Balance,
    string Currency,
    string Status);

public record RechargeRequestDto(decimal Amount, string PaymentMethod, string IdempotencyKey);

public record RechargeResponse(
    Guid RechargeId,
    decimal Amount,
    string Status,
    decimal NewBalance);

public record TransferRequestDto(
    string ReceiverEmail,
    decimal Amount,
    string IdempotencyKey,
    string? Notes);

public record TransferResponse(
    Guid TransactionId,
    string Reference,
    decimal Amount,
    decimal Fee,
    string Status,
    decimal SenderNewBalance);

public record TransactionHistoryItem(
    Guid Id,
    string Reference,
    string TransactionType,
    decimal Amount,
    decimal Fee,
    string Status,
    string Direction, // "In" or "Out"
    DateTime CreatedAt,
    string? CounterpartyEmail);

public record PagedResult<T>(
    IEnumerable<T> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);
