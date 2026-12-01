
using EWallet.Application.Dtos.Transfer;
using EWallet.Application.Exceptions;
using EWallet.Application.Services.Interfaces;
using EWallet.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace EWallet.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class TransferController(ITransferService service) : ControllerBase
{
    private readonly ITransferService _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(List<TransferResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TransferResponseDto>>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var transfers = await _service.GetAllAsync(cancellationToken);

        return Ok(transfers);
    }

    [HttpGet("{id:long}", Name = "GetTransferById")]
    [ProducesResponseType(typeof(TransferResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransferResponseDto>> GetByIdAsync(
        long id,
        CancellationToken cancellationToken)
    {
        var transfer = await _service.GetByIdAsync(id, cancellationToken);

        if (transfer is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Transfer not found",
                detail: $"Transfer with ID {id} was not found."
            );
        }

        return Ok(transfer);
    }

    [HttpGet("wallet/{walletId:long}")]
    [ProducesResponseType(typeof(List<TransferResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TransferResponseDto>>> GetByWalletIdAsync(
        long walletId,
        CancellationToken cancellationToken)
    {
        var transfers = await _service.GetByWalletIdAsync(
            walletId,
            cancellationToken);

        return Ok(transfers);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TransferResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TransferResponseDto>> CreateAsync([FromBody] CreateTransferRequestDto request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return BadRequest(new { message = "Header Idempotency-Key is required." });

        try
        {
            var result = await _service.CreateAsync(request, idempotencyKey, cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (IdempotencyConflictException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (DuplicateIdempotencyKeyException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
