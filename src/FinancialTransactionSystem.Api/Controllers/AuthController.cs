using FinancialTransactionSystem.Api.Constants;
using FinancialTransactionSystem.Api.Errors;
using FinancialTransactionSystem.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FinancialTransactionSystem.Api.Controllers;

[ApiController]
[Route("api/auth")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ProblemResponseFactory _problems;

    public AuthController(IAuthService authService, ProblemResponseFactory problems)
    {
        _authService = authService;
        _problems = problems;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(SecurityConstants.LoginRateLimitPolicy)]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : _problems.ErrorResult(HttpContext, result.Error!);
    }
}
