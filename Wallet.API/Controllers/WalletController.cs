using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Wallet.Application.DTOs.Wallets;
using Wallet.Application.Interfaces;

namespace Wallet.API.Controllers;

[ApiController]
[Route("api/wallet")]
[Produces("application/json")]
[Authorize]
[EnableRateLimiting("general")]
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
    [ProducesResponseType(typeof(WalletResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyWallet()
    {
        if (_currentUser.UserId is null) return Unauthorized();

        var result = await _walletService.GetMyWalletAsync(_currentUser.UserId.Value);
        return result.Succeeded ? Ok(result.Data) : NotFound(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpGet("balance")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBalance()
    {
        if (_currentUser.UserId is null) return Unauthorized();

        var result = await _walletService.GetBalanceAsync(_currentUser.UserId.Value);
        return result.Succeeded ? Ok(new { balance = result.Data }) : NotFound(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpPost("recharge")]
    [ProducesResponseType(typeof(RechargeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Recharge(RechargeRequestDto request)
    {
        if (_currentUser.UserId is null) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
            return BadRequest(new { error = "idempotencyKey is required.", code = "IDEMPOTENCY_KEY_REQUIRED" });

        var result = await _walletService.RechargeAsync(_currentUser.UserId.Value, request);
        return result.Succeeded ? Ok(result.Data) : BadRequest(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpPost("transfer")]
    [ProducesResponseType(typeof(TransferResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Transfer(TransferRequestDto request)
    {
        if (_currentUser.UserId is null) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
            return BadRequest(new { error = "idempotencyKey is required.", code = "IDEMPOTENCY_KEY_REQUIRED" });

        var result = await _walletService.TransferAsync(_currentUser.UserId.Value, request);
        return result.Succeeded ? Ok(result.Data) : BadRequest(new { error = result.Error, code = result.ErrorCode });
    }

    [HttpGet("history")]
    [ProducesResponseType(typeof(PagedResult<TransactionHistoryItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistory([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        if (_currentUser.UserId is null) return Unauthorized();

        var result = await _walletService.GetHistoryAsync(_currentUser.UserId.Value, pageNumber, pageSize);
        return result.Succeeded ? Ok(result.Data) : NotFound(new { error = result.Error, code = result.ErrorCode });
    }
}