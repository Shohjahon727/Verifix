using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Platform;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/platform")]
[EnableRateLimiting("authenticated")]
public class PlatformController(IPlatformService platformService) : ControllerBase
{
    [HttpGet("status")]
    [ProducesResponseType(typeof(ApiResponse<PlatformStatusDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PlatformStatusDto>>> GetStatus(
        CancellationToken cancellationToken)
    {
        var result = await platformService.GetStatusAsync(cancellationToken);
        return Ok(ApiResponse<PlatformStatusDto>.Ok(result));
    }
}
