using System.Security.Claims;

namespace Wallet.Application.Interfaces;

public interface IJwtTokenService
{
    (string token, DateTime expiresAt) GenerateAccessToken(Guid userId, string email, IList<string> roles);
    string GenerateRefreshToken();
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
}
