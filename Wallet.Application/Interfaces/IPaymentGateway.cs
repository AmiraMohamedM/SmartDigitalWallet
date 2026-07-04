namespace Wallet.Application.Interfaces;

public record PaymentGatewayResult(bool Success, string? GatewayReference, string? FailureReason);

public interface IPaymentGateway
{
    Task<PaymentGatewayResult> ChargeAsync(decimal amount, string currency, CancellationToken cancellationToken = default);
}
