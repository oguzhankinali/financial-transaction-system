using FinancialTransactionSystem.Api.Constants;
using FinancialTransactionSystem.Api.Errors;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Transactions;
using FinancialTransactionSystem.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialTransactionSystem.Api.Controllers;

[ApiController]
[Route("api")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionService _transactionService;
    private readonly ProblemResponseFactory _problems;

    public TransactionsController(ITransactionService transactionService, ProblemResponseFactory problems)
    {
        _transactionService = transactionService;
        _problems = problems;
    }

    [HttpPost("accounts/{id}/deposit")]
    [Authorize(Roles = nameof(UserRole.Operator))]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Deposit(
        long id,
        MoneyRequest request,
        [FromHeader(Name = RequestHeaders.IdempotencyKey)] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var command = new MoneyCommand(request.Amount, idempotencyKey);
        var result = await _transactionService.DepositAsync(id, command, cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("accounts/{id}/withdraw")]
    [Authorize(Roles = nameof(UserRole.Operator))]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Withdraw(
        long id,
        MoneyRequest request,
        [FromHeader(Name = RequestHeaders.IdempotencyKey)] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var command = new MoneyCommand(request.Amount, idempotencyKey);
        var result = await _transactionService.WithdrawAsync(id, command, cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("transfers")]
    [Authorize(Roles = nameof(UserRole.Operator))]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Transfer(
        TransferRequest request,
        [FromHeader(Name = RequestHeaders.IdempotencyKey)] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var command = new TransferCommand(
            request.SourceAccountId, request.TargetAccountId, request.Amount, idempotencyKey);
        var result = await _transactionService.TransferAsync(command, cancellationToken);

        return ToActionResult(result);
    }

    private IActionResult ToActionResult(Result<TransactionResponse> result)
    {
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, result.Value)
            : _problems.ErrorResult(HttpContext, result.Error!);
    }
}
