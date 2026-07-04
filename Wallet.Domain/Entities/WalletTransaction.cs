using Wallet.Domain.Common;
using Wallet.Domain.Enums;

namespace Wallet.Domain.Entities;

public class WalletTransaction : BaseEntity
{
    // Nullable because Recharge has no sender, and some flows have no receiver
    public Guid? SenderWalletId { get; set; }
    public WalletEntity? SenderWallet { get; set; }

    public Guid? ReceiverWalletId { get; set; }
    public WalletEntity? ReceiverWallet { get; set; }

    public decimal Amount { get; set; }
    public decimal Fee { get; set; } = 0m;
    public decimal Cashback { get; set; } = 0m;

    public TransactionType TransactionType { get; set; }
    public TransactionStatus Status { get; set; } = TransactionStatus.Pending;

    // Human-readable reference shown to the user, e.g. "TRX-20260702-XXXXX"
    public string Reference { get; set; } = string.Empty;

    // Used to safely retry the same client request without double-processing.
    // Unique index enforced in Infrastructure configuration.
    public string? IdempotencyKey { get; set; }

    public string? Notes { get; set; }
}
