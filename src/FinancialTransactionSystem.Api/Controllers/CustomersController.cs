using FinancialTransactionSystem.Api.Errors;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Customers;
using FinancialTransactionSystem.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialTransactionSystem.Api.Controllers;

[ApiController]
[Route("api/customers")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;
    private readonly ProblemResponseFactory _problems;

    public CustomersController(ICustomerService customerService, ProblemResponseFactory problems)
    {
        _customerService = customerService;
        _problems = problems;
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Operator))]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(SaveCustomerRequest request, CancellationToken cancellationToken)
    {
        var result = await _customerService.CreateAsync(request, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { id = result.Value!.Id }, result.Value)
            : Fail(result.Error!);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(long id, CancellationToken cancellationToken)
    {
        var result = await _customerService.GetAsync(id, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : Fail(result.Error!);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = nameof(UserRole.Operator))]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(long id, SaveCustomerRequest request, CancellationToken cancellationToken)
    {
        var result = await _customerService.UpdateAsync(id, request, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : Fail(result.Error!);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<CustomerResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] PagedQuery query, CancellationToken cancellationToken)
    {
        var result = await _customerService.ListAsync(query, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : Fail(result.Error!);
    }

    private IActionResult Fail(Error error)
    {
        return _problems.ErrorResult(HttpContext, error);
    }
}
