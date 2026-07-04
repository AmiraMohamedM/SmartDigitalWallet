namespace Wallet.Domain.Enums;

public enum WalletStatus
{
    Active = 1,
    Frozen = 2,
    Closed = 3
}

public enum TransactionType
{
    Recharge = 1,
    Transfer = 2,
    Withdrawal = 3,
    Payment = 4,
    Refund = 5,
    Cashback = 6
}

public enum TransactionStatus
{
    Pending = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4
}

public enum RechargeStatus
{
    Pending = 1,
    Completed = 2,
    Failed = 3
}
