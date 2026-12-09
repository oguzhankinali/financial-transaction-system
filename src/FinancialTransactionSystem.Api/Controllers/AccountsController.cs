using FinancialTransactionSystem.Api.Errors;
using FinancialTransactionSystem.Application.Accounts;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialTransactionSystem.Api.Controllers;

[ApiController]
[Route("api")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class AccountsController : ControllerBase
{
    private readonly IAccountService _accountService;
    private readonly ProblemResponseFactory _problems;

    public AccountsController(IAccountService accountService, ProblemResponseFactory problems)
    {
        _accountService = accountService;
        _problems = problems;
    }

    [HttpPost("customers/{customerId}/accounts")]
    [Authorize(Roles = nameof(UserRole.Operator))]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(long customerId, CancellationToken cancellationToken)
    {
        var result = await _accountService.CreateAsync(customerId, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { id = result.Value!.Id }, result.Value)
            : Fail(result.Error!);
    }

    [HttpGet("customers/{customerId}/accounts")]
    [ProducesResponseType(typeof(PagedResult<AccountResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListByCustomer(
        long customerId, [FromQuery] PagedQuery query, CancellationToken cancellationToken)
    {
        var result = await _accountService.ListByCustomerAsync(customerId, query, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : Fail(result.Error!);
    }

    [HttpGet("accounts/{id}")]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(long id, CancellationToken cancellationToken)
    {
        var result = await _accountService.GetAsync(id, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : Fail(result.Error!);
    }

    [HttpPatch("accounts/{id}/status")]
    [Authorize(Roles = nameof(UserRole.Operator))]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(
        long id, UpdateAccountStatusRequest request, CancellationToken cancellationToken)
    {
        var result = await _accountService.UpdateStatusAsync(id, request, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : Fail(result.Error!);
    }

    private IActionResult Fail(Error error)
    {
        return _problems.ErrorResult(HttpContext, error);
    }
}
