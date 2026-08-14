using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Attendance;
using Verifix.Application.DTOs.Auth;
using Verifix.Application.DTOs.Companies;
using Verifix.Application.DTOs.Employees;
using Verifix.Application.DTOs.WorkZones;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register(
        [FromBody] RegisterRequest request,
        [FromServices] IValidator<RegisterRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await authService.RegisterAsync(request, cancellationToken);
        return Ok(ApiResponse<AuthResponse>.Ok(result, "Registration successful."));
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(
        [FromBody] LoginRequest request,
        [FromServices] IValidator<LoginRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await authService.LoginAsync(request, cancellationToken);
        return Ok(ApiResponse<AuthResponse>.Ok(result, "Login successful."));
    }

    [Authorize]
    [HttpPost("switch-company")]
    [ProducesResponseType(typeof(ApiResponse<SwitchCompanyResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SwitchCompanyResponse>>> SwitchCompany(
        [FromBody] SwitchCompanyRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.SwitchCompanyAsync(request, cancellationToken);
        return Ok(ApiResponse<SwitchCompanyResponse>.Ok(result, "Company switched."));
    }
}
