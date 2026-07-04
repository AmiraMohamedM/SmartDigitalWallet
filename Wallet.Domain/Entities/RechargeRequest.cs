using Wallet.Domain.Common;
using Wallet.Domain.Enums;

namespace Wallet.Domain.Entities;

public class RechargeRequest : BaseEntity
{
    public Guid WalletId { get; set; }
    public WalletEntity? Wallet { get; set; }

    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = "Mock"; // "Mock" for now, "Stripe"/"Paymob" later
    public RechargeStatus Status { get; set; } = RechargeStatus.Pending;

    public string? IdempotencyKey { get; set; }
    public string? GatewayReference { get; set; }
    public string? FailureReason { get; set; }
}
