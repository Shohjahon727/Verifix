using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Jobs;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/jobs")]
[EnableRateLimiting("authenticated")]
public class JobsController(IBackgroundJobService jobService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<BackgroundJobDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<BackgroundJobDto>>> Enqueue(
        [FromBody] EnqueueJobRequest request,
        [FromServices] IValidator<EnqueueJobRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await jobService.EnqueueAsync(request, cancellationToken);
        return Ok(ApiResponse<BackgroundJobDto>.Ok(result, "Background job enqueued."));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BackgroundJobDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<BackgroundJobDto>>>> GetAll(
        [FromQuery] JobQuery query,
        [FromServices] IValidator<JobQuery> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await jobService.GetAllAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<BackgroundJobDto>>.Ok(result));
    }

    [HttpGet("schedules")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<JobScheduleDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<JobScheduleDto>>>> GetSchedules(
        CancellationToken cancellationToken)
    {
        var result = await jobService.GetSchedulesAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<JobScheduleDto>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<BackgroundJobDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<BackgroundJobDto>>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await jobService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<BackgroundJobDto>.Ok(result));
    }
}
