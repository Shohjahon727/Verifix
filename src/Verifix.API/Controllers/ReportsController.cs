using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Reports;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/reports")]
public class ReportsController(IReportService reportService) : ControllerBase
{
    [HttpGet("attendance/daily")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AttendanceDailyReportDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<AttendanceDailyReportDto>>>> GetDailyAttendance(
        [FromQuery] AttendanceReportQuery query,
        [FromServices] IValidator<AttendanceReportQuery> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await reportService.GetDailyAttendanceAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<AttendanceDailyReportDto>>.Ok(result));
    }

    [HttpGet("attendance/summary")]
    [ProducesResponseType(typeof(ApiResponse<AttendanceSummaryReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AttendanceSummaryReportDto>>> GetAttendanceSummary(
        [FromQuery] AttendanceReportQuery query,
        [FromServices] IValidator<AttendanceReportQuery> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await reportService.GetAttendanceSummaryAsync(query, cancellationToken);
        return Ok(ApiResponse<AttendanceSummaryReportDto>.Ok(result));
    }

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ApiResponse<DashboardReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DashboardReportDto>>> GetDashboard(
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken)
    {
        var result = await reportService.GetDashboardAsync(date, cancellationToken);
        return Ok(ApiResponse<DashboardReportDto>.Ok(result));
    }
}
