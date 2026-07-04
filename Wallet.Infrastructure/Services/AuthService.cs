using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Wallet.Application.Common;
using Wallet.Application.DTOs.Auth;
using Wallet.Application.Interfaces;
using Wallet.Domain.Entities;
using Wallet.Domain.Enums;
using Wallet.Infrastructure.Identity;

namespace Wallet.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IApplicationDbContext _db;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        IApplicationDbContext db,
        IJwtTokenService jwtTokenService,
        IEmailService emailService,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _db = db;
        _jwtTokenService = jwtTokenService;
        _emailService = emailService;
        _configuration = configuration;
    }

    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request)
    {
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser is not null)
            return Result<AuthResponse>.Failure("Email is already registered.", "EMAIL_TAKEN");

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName,
            PhoneNumber = request.Phone,
            IsVerified = false
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join(" ", createResult.Errors.Select(e => e.Description));
            return Result<AuthResponse>.Failure(errors, "REGISTRATION_FAILED");
        }

        await _userManager.AddToRoleAsync(user, "User");

        // Wallet is created in the same beat as the user so nobody ends up
        // registered without a wallet if a later step fails independently.
        _db.Wallets.Add(new WalletEntity
        {
            UserId = user.Id,
            Balance = 0m,
            Currency = "EGP",
            Status = WalletStatus.Active
        });
        await _db.SaveChangesAsync();

        var emailToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(System.Text.Encoding.UTF8.GetBytes(emailToken));
        var frontendUrl = _configuration["FrontendUrl"] ?? "https://localhost:5001";
        var verificationLink = $"{frontendUrl}/verify-email?email={Uri.EscapeDataString(user.Email!)}&token={encodedToken}";

        await _emailService.SendEmailVerificationAsync(user.Email!, user.FullName, verificationLink);

        return await IssueTokensAsync(user);
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return Result<AuthResponse>.Failure("Invalid email or password.", "INVALID_CREDENTIALS");

        if (user.IsBlocked)
            return Result<AuthResponse>.Failure("This account has been blocked.", "ACCOUNT_BLOCKED");

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
            return Result<AuthResponse>.Failure("Invalid email or password.", "INVALID_CREDENTIALS");

        return await IssueTokensAsync(user);
    }

    public async Task<Result<AuthResponse>> RefreshTokenAsync(string refreshToken)
    {
        var storedToken = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == refreshToken);
        if (storedToken is null || !storedToken.IsActive)
            return Result<AuthResponse>.Failure("Invalid or expired refresh token.", "INVALID_REFRESH_TOKEN");

        var user = await _userManager.FindByIdAsync(storedToken.UserId.ToString());
        if (user is null)
            return Result<AuthResponse>.Failure("User not found.", "USER_NOT_FOUND");

        // Rotate: revoke the old refresh token and issue a brand new pair.
        storedToken.IsRevoked = true;

        var newTokens = await IssueTokensAsync(user);
        if (newTokens.Succeeded && newTokens.Data is not null)
            storedToken.ReplacedByToken = newTokens.Data.RefreshToken;

        await _db.SaveChangesAsync();
        return newTokens;
    }

    public async Task<Result> LogoutAsync(string refreshToken)
    {
        var storedToken = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == refreshToken);
        if (storedToken is null)
            return Result.Success(); // already gone, nothing to do

        storedToken.IsRevoked = true;
        await _db.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result> VerifyEmailAsync(VerifyEmailRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return Result.Failure("User not found.", "USER_NOT_FOUND");

        var decodedBytes = WebEncoders.Base64UrlDecode(request.Token);
        var decodedToken = System.Text.Encoding.UTF8.GetString(decodedBytes);

        var confirmResult = await _userManager.ConfirmEmailAsync(user, decodedToken);
        if (!confirmResult.Succeeded)
            return Result.Failure("Invalid or expired verification token.", "INVALID_TOKEN");

        user.IsVerified = true;
        await _userManager.UpdateAsync(user);

        return Result.Success();
    }

    public async Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return Result.Success(); // don't reveal whether the email exists

        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(System.Text.Encoding.UTF8.GetBytes(resetToken));
        var frontendUrl = _configuration["FrontendUrl"] ?? "https://localhost:5001";
        var resetLink = $"{frontendUrl}/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={encodedToken}";

        await _emailService.SendPasswordResetAsync(user.Email!, user.FullName, resetLink);
        return Result.Success();
    }

    public async Task<Result> ResetPasswordAsync(ResetPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return Result.Failure("Invalid request.", "INVALID_REQUEST");

        var decodedBytes = WebEncoders.Base64UrlDecode(request.Token);
        var decodedToken = System.Text.Encoding.UTF8.GetString(decodedBytes);

        var resetResult = await _userManager.ResetPasswordAsync(user, decodedToken, request.NewPassword);
        if (!resetResult.Succeeded)
        {
            var errors = string.Join(" ", resetResult.Errors.Select(e => e.Description));
            return Result.Failure(errors, "RESET_FAILED");
        }

        return Result.Success();
    }

    public async Task<Result> ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result.Failure("User not found.", "USER_NOT_FOUND");

        var changeResult = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!changeResult.Succeeded)
        {
            var errors = string.Join(" ", changeResult.Errors.Select(e => e.Description));
            return Result.Failure(errors, "CHANGE_PASSWORD_FAILED");
        }

        return Result.Success();
    }

    private async Task<Result<AuthResponse>> IssueTokensAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var (accessToken, expiresAt) = _jwtTokenService.GenerateAccessToken(user.Id, user.Email!, roles);
        var refreshTokenValue = _jwtTokenService.GenerateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            Token = refreshTokenValue,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        });
        await _db.SaveChangesAsync();

        return Result<AuthResponse>.Success(new AuthResponse(
            accessToken, refreshTokenValue, expiresAt, user.Email!, user.FullName));
    }
}
