using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/transactions")]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionService _transactions;

    public TransactionsController(ITransactionService transactions)
    {
        _transactions = transactions;
    }

    [HttpGet]
    [HttpGet("mine")]
    public async Task<ActionResult<ApiResponse<PagedResult<TransactionDto>>>> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<PagedResult<TransactionDto>>.Fail("Unauthorized."));
        }

        var result = await _transactions.GetMineAsync(userId, page, pageSize);
        return Ok(ApiResponse<PagedResult<TransactionDto>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> GetById(Guid id)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<TransactionDto>.Fail("Unauthorized."));
        }

        var transaction = await _transactions.GetByIdAsync(id, userId);
        if (transaction is null)
        {
            return NotFound(ApiResponse<TransactionDto>.Fail("Transaction not found."));
        }

        return Ok(ApiResponse<TransactionDto>.Ok(transaction));
    }

    [HttpPost("{id:guid}/confirm")]
    [HttpPut("{id:guid}/confirm")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> Confirm(Guid id)
    {
        return await Mutate(id, (svc, uid) => svc.ConfirmAsync(id, uid));
    }

    [HttpPost("{id:guid}/complete")]
    [HttpPut("{id:guid}/complete")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> Complete(Guid id)
    {
        return await Mutate(id, (svc, uid) => svc.CompleteAsync(id, uid));
    }

    [HttpPost("{id:guid}/cancel")]
    [HttpPut("{id:guid}/cancel")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> Cancel(Guid id)
    {
        return await Mutate(id, (svc, uid) => svc.CancelAsync(id, uid));
    }

    private async Task<ActionResult<ApiResponse<TransactionDto>>> Mutate(
        Guid id,
        Func<ITransactionService, string, Task<(bool Success, TransactionDto? Data, string Message)>> action)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<TransactionDto>.Fail("Unauthorized."));
        }

        var (success, data, message) = await action(_transactions, userId);
        if (!success || data is null)
        {
            if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound(ApiResponse<TransactionDto>.Fail(message));
            }

            if (message.Contains("Not allowed", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            return BadRequest(ApiResponse<TransactionDto>.Fail(message));
        }

        return Ok(ApiResponse<TransactionDto>.Ok(data, message));
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
}
