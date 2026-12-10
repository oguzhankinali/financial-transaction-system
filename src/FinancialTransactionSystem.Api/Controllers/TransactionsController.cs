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
    private readonly ITransactionQueryService _queryService;
    private readonly ProblemResponseFactory _problems;

    public TransactionsController(
        ITransactionService transactionService,
        ITransactionQueryService queryService,
        ProblemResponseFactory problems)
    {
        _transactionService = transactionService;
        _queryService = queryService;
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

    [HttpGet("accounts/{id}/transactions")]
    [ProducesResponseType(typeof(PagedResult<TransactionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListByAccount(
        long id, [FromQuery] TransactionHistoryQuery query, CancellationToken cancellationToken)
    {
        var result = await _queryService.ListByAccountAsync(id, query, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : _problems.ErrorResult(HttpContext, result.Error!);
    }

    [HttpGet("transactions/{id}")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(long id, CancellationToken cancellationToken)
    {
        var result = await _queryService.GetAsync(id, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : _problems.ErrorResult(HttpContext, result.Error!);
    }

    private IActionResult ToActionResult(Result<TransactionResponse> result)
    {
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { id = result.Value!.Id }, result.Value)
            : _problems.ErrorResult(HttpContext, result.Error!);
    }
}
