using EWallet.Application.Dtos.TopUps;
using EWallet.Application.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EWallet.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class TopUpController(ITopUpService service) : ControllerBase
{
    private readonly ITopUpService _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(List<TopUpResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TopUpResponseDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        var result = await _service.GetAllAsync(cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:long}", Name = "GetTopUpById")]
    [ProducesResponseType(typeof(TopUpResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TopUpResponseDto>> GetById(
        long id,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetByIdAsync(id, cancellationToken);

        if (result is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Top-up request not found",
                detail: $"Top-up request with ID {id} was not found."
            );
        }

        return Ok(result);
    }

    [HttpGet("wallet/{walletId:long}")]
    [ProducesResponseType(typeof(List<TopUpResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TopUpResponseDto>>> GetByWallet(
        long walletId,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetByWalletIdAsync(
            walletId,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TopUpResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TopUpResponseDto>> Create(
        [FromBody] CreateTopUpRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return BadRequest(new { message = "Header Idempotency-Key is required." });

        try
        {
            var result = await _service.CreateAsync(request, idempotencyKey, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:long}/confirm")]
    [ProducesResponseType(typeof(TopUpResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TopUpResponseDto>> ConfirmAsync(long id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _service.ConfirmAsync(id, cancellationToken);

            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
