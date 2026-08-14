using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Ai;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/ai")]
public class AiController(IAiInsightService aiInsightService) : ControllerBase
{
    [HttpPost("scan")]
    [ProducesResponseType(typeof(ApiResponse<AiScanResultDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AiScanResultDto>>> Scan(
        [FromBody] AiScanRequest request,
        [FromServices] IValidator<AiScanRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await aiInsightService.ScanAsync(request, cancellationToken);
        return Ok(ApiResponse<AiScanResultDto>.Ok(result, "AI scan completed."));
    }

    [HttpGet("insights")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AiInsightDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<AiInsightDto>>>> GetInsights(
        [FromQuery] AiInsightQuery query,
        [FromServices] IValidator<AiInsightQuery> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await aiInsightService.GetInsightsAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<AiInsightDto>>.Ok(result));
    }

    [HttpGet("insights/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AiInsightDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AiInsightDto>>> GetInsightById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await aiInsightService.GetInsightByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<AiInsightDto>.Ok(result));
    }

    [HttpPost("insights/{id:guid}/acknowledge")]
    [ProducesResponseType(typeof(ApiResponse<AiInsightDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AiInsightDto>>> Acknowledge(
        Guid id,
        [FromBody] AcknowledgeInsightRequest request,
        CancellationToken cancellationToken)
    {
        var result = await aiInsightService.AcknowledgeAsync(id, request, cancellationToken);
        return Ok(ApiResponse<AiInsightDto>.Ok(result, "Insight acknowledged."));
    }

    [HttpGet("burnout")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<BurnoutRiskDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BurnoutRiskDto>>>> GetBurnoutRisks(
        [FromQuery] BurnoutRiskQuery query,
        CancellationToken cancellationToken)
    {
        var result = await aiInsightService.GetBurnoutRisksAsync(query, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<BurnoutRiskDto>>.Ok(result));
    }
}
