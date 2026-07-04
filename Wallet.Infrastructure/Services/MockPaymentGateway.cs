using Wallet.Application.Interfaces;

namespace Wallet.Infrastructure.Services;

// Stand-in for a real gateway (Stripe/Paymob). Swap this implementation later
// without touching WalletService — that's the point of depending on IPaymentGateway.
public class MockPaymentGateway : IPaymentGateway
{
    public async Task<PaymentGatewayResult> ChargeAsync(
        decimal amount, string currency, CancellationToken cancellationToken = default)
    {
        await Task.Delay(300, cancellationToken); // simulate network latency

        // Simulate a rare failure so the failure path is exercised in testing.
        if (amount == 13m)
            return new PaymentGatewayResult(false, null, "Card declined (simulated).");

        return new PaymentGatewayResult(true, $"MOCK-{Guid.NewGuid():N}", null);
    }
}
