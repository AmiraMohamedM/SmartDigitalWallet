using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Application.DTOs.Wallets;
using Wallet.Application.Interfaces;

namespace Wallet.API.Controllers;

[ApiController]
[Route("api/wallet")]
[Authorize]
public class WalletController : ControllerBase
{
    private readonly IWalletService _walletService;
    private readonly ICurrentUserService _currentUser;

    public WalletController(IWalletService walletService, ICurrentUserService currentUser)
    {
        _walletService = walletService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyWallet()
    {
        if (_currentUser.UserId is null) return Unauthorized();

        var result = await _walletService.GetMyWalletAsync(_currentUser.UserId.Value);
        return result.Succeeded ? Ok(result.Data) : NotFound(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpGet("balance")]
    public async Task<IActionResult> GetBalance()
    {
        if (_currentUser.UserId is null) return Unauthorized();

        var result = await _walletService.GetBalanceAsync(_currentUser.UserId.Value);
        return result.Succeeded ? Ok(new { balance = result.Data }) : NotFound(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpPost("recharge")]
    public async Task<IActionResult> Recharge(RechargeRequestDto request)
    {
        if (_currentUser.UserId is null) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
            return BadRequest(new { error = "Idempotency-Key is required.", code = "IDEMPOTENCY_KEY_REQUIRED" });

        var result = await _walletService.RechargeAsync(_currentUser.UserId.Value, request);
        return result.Succeeded ? Ok(result.Data) : BadRequest(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpPost("transfer")]
    public async Task<IActionResult> Transfer(TransferRequestDto request)
    {
        if (_currentUser.UserId is null) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
            return BadRequest(new { error = "Idempotency-Key is required.", code = "IDEMPOTENCY_KEY_REQUIRED" });

        var result = await _walletService.TransferAsync(_currentUser.UserId.Value, request);
        return result.Succeeded ? Ok(result.Data) : BadRequest(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        if (_currentUser.UserId is null) return Unauthorized();

        var result = await _walletService.GetHistoryAsync(_currentUser.UserId.Value, pageNumber, pageSize);
        return result.Succeeded ? Ok(result.Data) : NotFound(new { error = result.Error, code = result.ErrorCode });
    }
}
