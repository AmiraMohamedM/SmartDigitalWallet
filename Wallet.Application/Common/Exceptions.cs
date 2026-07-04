namespace Wallet.Application.Common;

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

public class InsufficientBalanceException : Exception
{
    public InsufficientBalanceException(string message) : base(message) { }
}

public class WalletFrozenException : Exception
{
    public WalletFrozenException(string message) : base(message) { }
}

public class DailyLimitExceededException : Exception
{
    public DailyLimitExceededException(string message) : base(message) { }
}

public class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(string message) : base(message) { }
}
