using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Payroll;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/payroll")]
public class PayrollController(IPayrollService payrollService) : ControllerBase
{
    [HttpPost("calculate")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PayrollRecordDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PayrollRecordDto>>>> Calculate(
        [FromBody] CalculatePayrollRequest request,
        [FromServices] IValidator<CalculatePayrollRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await payrollService.CalculateAsync(request, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<PayrollRecordDto>>.Ok(result, "Payroll calculated."));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PayrollRecordDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<PayrollRecordDto>>>> GetAll(
        [FromQuery] PayrollQuery query,
        CancellationToken cancellationToken)
    {
        var result = await payrollService.GetAllAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<PayrollRecordDto>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PayrollRecordDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PayrollRecordDto>>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await payrollService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<PayrollRecordDto>.Ok(result));
    }

    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(typeof(ApiResponse<PayrollRecordDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PayrollRecordDto>>> Approve(
        Guid id,
        [FromBody] ApprovePayrollRequest request,
        CancellationToken cancellationToken)
    {
        var result = await payrollService.ApproveAsync(id, request, cancellationToken);
        return Ok(ApiResponse<PayrollRecordDto>.Ok(result, "Payroll approved."));
    }
}
