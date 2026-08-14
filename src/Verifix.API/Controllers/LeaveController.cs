using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Leaves;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/leave")]
public class LeaveController(ILeaveService leaveService) : ControllerBase
{
    [HttpGet("requests")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<LeaveRequestDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<LeaveRequestDto>>>> GetRequests(
        [FromQuery] LeaveRequestQuery query,
        CancellationToken cancellationToken)
    {
        var result = await leaveService.GetRequestsAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<LeaveRequestDto>>.Ok(result));
    }

    [HttpGet("requests/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequestDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> GetRequestById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await leaveService.GetRequestByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<LeaveRequestDto>.Ok(result));
    }

    [HttpPost("requests")]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequestDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> CreateRequest(
        [FromBody] CreateLeaveRequest request,
        [FromServices] IValidator<CreateLeaveRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await leaveService.CreateRequestAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetRequestById), new { id = result.Id }, ApiResponse<LeaveRequestDto>.Ok(result, "Leave request submitted."));
    }

    [HttpPost("requests/{id:guid}/approve")]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequestDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> Approve(
        Guid id,
        [FromBody] ReviewLeaveRequest request,
        CancellationToken cancellationToken)
    {
        var result = await leaveService.ApproveAsync(id, request, cancellationToken);
        return Ok(ApiResponse<LeaveRequestDto>.Ok(result, "Leave request approved."));
    }

    [HttpPost("requests/{id:guid}/reject")]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequestDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> Reject(
        Guid id,
        [FromBody] ReviewLeaveRequest request,
        CancellationToken cancellationToken)
    {
        var result = await leaveService.RejectAsync(id, request, cancellationToken);
        return Ok(ApiResponse<LeaveRequestDto>.Ok(result, "Leave request rejected."));
    }

    [HttpPost("requests/{id:guid}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<LeaveRequestDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var result = await leaveService.CancelAsync(id, cancellationToken);
        return Ok(ApiResponse<LeaveRequestDto>.Ok(result, "Leave request cancelled."));
    }

    [HttpGet("balances/{employeeId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<LeaveBalanceDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LeaveBalanceDto>>>> GetBalances(
        Guid employeeId,
        [FromQuery] int? year,
        CancellationToken cancellationToken)
    {
        var result = await leaveService.GetBalancesAsync(employeeId, year, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<LeaveBalanceDto>>.Ok(result));
    }

    [HttpPut("balances")]
    [ProducesResponseType(typeof(ApiResponse<LeaveBalanceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<LeaveBalanceDto>>> UpsertBalance(
        [FromBody] UpsertLeaveBalanceRequest request,
        [FromServices] IValidator<UpsertLeaveBalanceRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await leaveService.UpsertBalanceAsync(request, cancellationToken);
        return Ok(ApiResponse<LeaveBalanceDto>.Ok(result, "Leave balance updated."));
    }
}
