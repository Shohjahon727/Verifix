using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Shifts;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/[controller]")]
public class ShiftsController(IShiftService shiftService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ShiftDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<ShiftDto>>>> GetAll(
        [FromQuery] ShiftQuery query,
        CancellationToken cancellationToken)
    {
        var result = await shiftService.GetAllAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<ShiftDto>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ShiftDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ShiftDto>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await shiftService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<ShiftDto>.Ok(result));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ShiftDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<ShiftDto>>> Create(
        [FromBody] CreateShiftRequest request,
        [FromServices] IValidator<CreateShiftRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await shiftService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<ShiftDto>.Ok(result, "Shift created."));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ShiftDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ShiftDto>>> Update(
        Guid id,
        [FromBody] UpdateShiftRequest request,
        [FromServices] IValidator<UpdateShiftRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await shiftService.UpdateAsync(id, request, cancellationToken);
        return Ok(ApiResponse<ShiftDto>.Ok(result, "Shift updated."));
    }

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<ShiftDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ShiftDto>>> Cancel(
        Guid id,
        [FromBody] CancelShiftRequest request,
        CancellationToken cancellationToken)
    {
        var result = await shiftService.CancelAsync(id, request, cancellationToken);
        return Ok(ApiResponse<ShiftDto>.Ok(result, "Shift cancelled."));
    }
}
