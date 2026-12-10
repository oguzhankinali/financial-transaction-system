using FinancialTransactionSystem.Api.Errors;
using FinancialTransactionSystem.Application.Common;
using FinancialTransactionSystem.Application.Reports;
using Microsoft.AspNetCore.Mvc;

namespace FinancialTransactionSystem.Api.Controllers;

[ApiController]
[Route("api/reports")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly ProblemResponseFactory _problems;

    public ReportsController(IReportService reportService, ProblemResponseFactory problems)
    {
        _reportService = reportService;
        _problems = problems;
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(ReportSummaryResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(
        [FromQuery] ReportSummaryQuery query, CancellationToken cancellationToken)
    {
        var result = await _reportService.GetSummaryAsync(query, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : Fail(result.Error!);
    }

    [HttpGet("accounts/{id}")]
    [ProducesResponseType(typeof(AccountReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAccountReport(
        long id, [FromQuery] ReportRangeQuery query, CancellationToken cancellationToken)
    {
        var result = await _reportService.GetAccountReportAsync(id, query, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : Fail(result.Error!);
    }

    [HttpGet("status")]
    [ProducesResponseType(typeof(StatusReportResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatusReport(
        [FromQuery] ReportRangeQuery query, CancellationToken cancellationToken)
    {
        var result = await _reportService.GetStatusReportAsync(query, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : Fail(result.Error!);
    }

    private IActionResult Fail(Error error)
    {
        return _problems.ErrorResult(HttpContext, error);
    }
}
