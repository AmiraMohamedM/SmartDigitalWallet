using FluentValidation;
using Wallet.Application.DTOs.Wallets;

namespace Wallet.Application.Validators;

public class RechargeRequestValidator : AbstractValidator<RechargeRequestDto>
{
    public RechargeRequestValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(50000);
        RuleFor(x => x.PaymentMethod).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}

public class TransferRequestValidator : AbstractValidator<TransferRequestDto>
{
    public TransferRequestValidator()
    {
        RuleFor(x => x.ReceiverEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}
