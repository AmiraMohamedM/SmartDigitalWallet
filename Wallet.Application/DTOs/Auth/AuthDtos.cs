namespace Wallet.Application.DTOs.Auth;

public record RegisterRequest(string FullName, string Email, string Phone, string Password);

public record LoginRequest(string Email, string Password);

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAt,
    string Email,
    string FullName);

public record RefreshTokenRequest(string RefreshToken);

public record VerifyEmailRequest(string Email, string Token);

public record ForgotPasswordRequest(string Email);

public record ResetPasswordRequest(string Email, string Token, string NewPassword);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
