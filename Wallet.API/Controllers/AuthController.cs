using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Application.DTOs.Auth;
using Wallet.Application.Interfaces;

namespace Wallet.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUser;

    public AuthController(IAuthService authService, ICurrentUserService currentUser)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var result = await _authService.RegisterAsync(request);
        return result.Succeeded ? Ok(result.Data) : BadRequest(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);
        return result.Succeeded ? Ok(result.Data) : Unauthorized(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken(RefreshTokenRequest request)
    {
        var result = await _authService.RefreshTokenAsync(request.RefreshToken);
        return result.Succeeded ? Ok(result.Data) : Unauthorized(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(RefreshTokenRequest request)
    {
        await _authService.LogoutAsync(request.RefreshToken);
        return NoContent();
    }

    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request)
    {
        var result = await _authService.VerifyEmailAsync(request);
        return result.Succeeded ? Ok(new { message = "Email verified successfully." }) : BadRequest(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
    {
        await _authService.ForgotPasswordAsync(request);
        // Always return 200 regardless of whether the email exists, to avoid leaking account existence.
        return Ok(new { message = "If that email exists, a reset link has been sent." });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var result = await _authService.ResetPasswordAsync(request);
        return result.Succeeded ? Ok(new { message = "Password reset successfully." }) : BadRequest(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (_currentUser.UserId is null) return Unauthorized();

        var result = await _authService.ChangePasswordAsync(_currentUser.UserId.Value, request);
        return result.Succeeded ? Ok(new { message = "Password changed successfully." }) : BadRequest(new { error = result.Error, code = result.ErrorCode });
    }
}
