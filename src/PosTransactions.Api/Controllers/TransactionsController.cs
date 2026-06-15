using Microsoft.AspNetCore.Mvc;
using PosTransactions.Application.DTOs;
using PosTransactions.Application.Interfaces;

namespace PosTransactions.Api.Controllers;

[ApiController]
[Route("v1/pos/transactions")]
public sealed class TransactionsController(ITransactionService _transactionService) : ControllerBase
{
    [HttpPost("authorize")]
    [ProducesResponseType(typeof(AuthorizeTransactionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AuthorizeTransactionResponse>> Authorize(
        [FromBody] AuthorizeTransactionRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _transactionService.AuthorizeAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("confirm")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Confirm(
        [FromBody] ConfirmTransactionRequest request,
        CancellationToken cancellationToken)
    {
        await _transactionService.ConfirmAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("void")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Void(
        [FromBody] VoidTransactionRequest request,
        CancellationToken cancellationToken)
    {
        await _transactionService.VoidAsync(request, cancellationToken);
        return NoContent();
    }
}
