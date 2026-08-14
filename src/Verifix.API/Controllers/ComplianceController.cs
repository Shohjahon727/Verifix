using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Compliance;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/compliance")]
public class ComplianceController(IComplianceService complianceService) : ControllerBase
{
    [HttpPost("audit")]
    [ProducesResponseType(typeof(ApiResponse<ComplianceAuditResultDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ComplianceAuditResultDto>>> RunAudit(
        [FromBody] ComplianceAuditRequest request,
        [FromServices] IValidator<ComplianceAuditRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await complianceService.RunAuditAsync(request, cancellationToken);
        return Ok(ApiResponse<ComplianceAuditResultDto>.Ok(result, "Compliance audit completed."));
    }

    [HttpGet("violations")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ComplianceViolationDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<ComplianceViolationDto>>>> GetViolations(
        [FromQuery] ComplianceViolationQuery query,
        [FromServices] IValidator<ComplianceViolationQuery> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await complianceService.GetViolationsAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<ComplianceViolationDto>>.Ok(result));
    }

    [HttpGet("violations/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ComplianceViolationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ComplianceViolationDto>>> GetViolationById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await complianceService.GetViolationByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<ComplianceViolationDto>.Ok(result));
    }

    [HttpPost("violations/{id:guid}/resolve")]
    [ProducesResponseType(typeof(ApiResponse<ComplianceViolationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ComplianceViolationDto>>> Resolve(
        Guid id,
        [FromBody] ResolveComplianceViolationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await complianceService.ResolveAsync(id, request, cancellationToken);
        return Ok(ApiResponse<ComplianceViolationDto>.Ok(result, "Violation resolved."));
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(ApiResponse<ComplianceSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ComplianceSummaryDto>>> GetSummary(
        CancellationToken cancellationToken)
    {
        var result = await complianceService.GetSummaryAsync(cancellationToken);
        return Ok(ApiResponse<ComplianceSummaryDto>.Ok(result));
    }
}
