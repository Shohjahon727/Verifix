using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Verifix.Application.Common;
using Verifix.Application.DTOs.WorkZones;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/[controller]")]
public class WorkZonesController(IWorkZoneService workZoneService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<WorkZoneDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WorkZoneDto>>>> GetAll(CancellationToken cancellationToken)
    {
        var result = await workZoneService.GetAllAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<WorkZoneDto>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<WorkZoneDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<WorkZoneDto>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await workZoneService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<WorkZoneDto>.Ok(result));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<WorkZoneDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<WorkZoneDto>>> Create(
        [FromBody] CreateWorkZoneRequest request,
        [FromServices] IValidator<CreateWorkZoneRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await workZoneService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<WorkZoneDto>.Ok(result, "Work zone created."));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<WorkZoneDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<WorkZoneDto>>> Update(
        Guid id,
        [FromBody] UpdateWorkZoneRequest request,
        CancellationToken cancellationToken)
    {
        var result = await workZoneService.UpdateAsync(id, request, cancellationToken);
        return Ok(ApiResponse<WorkZoneDto>.Ok(result, "Work zone updated."));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse>> Delete(Guid id, CancellationToken cancellationToken)
    {
        await workZoneService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Work zone deleted."));
    }
}
