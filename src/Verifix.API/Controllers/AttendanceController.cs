using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Attendance;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/[controller]")]
public class AttendanceController(IAttendanceService attendanceService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AttendanceLogDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<AttendanceLogDto>>>> GetAll(
        [FromQuery] AttendanceQuery query,
        CancellationToken cancellationToken)
    {
        var result = await attendanceService.GetAllAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<AttendanceLogDto>>.Ok(result));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<AttendanceLogDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<AttendanceLogDto>>> Create(
        [FromBody] CreateAttendanceRequest request,
        [FromServices] IValidator<CreateAttendanceRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await attendanceService.CreateAsync(request, cancellationToken);
        return Created(string.Empty, ApiResponse<AttendanceLogDto>.Ok(result, "Attendance recorded."));
    }
}
