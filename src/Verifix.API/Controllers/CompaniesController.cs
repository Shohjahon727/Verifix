using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Companies;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/[controller]")]
public class CompaniesController(ICompanyService companyService) : ControllerBase
{
    [HttpGet("current")]
    [ProducesResponseType(typeof(ApiResponse<CompanyDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CompanyDto>>> GetCurrent(CancellationToken cancellationToken)
    {
        var result = await companyService.GetCurrentCompanyAsync(cancellationToken);
        return Ok(ApiResponse<CompanyDto>.Ok(result));
    }

    [HttpPut("current")]
    [ProducesResponseType(typeof(ApiResponse<CompanyDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CompanyDto>>> UpdateCurrent(
        [FromBody] UpdateCompanyRequest request,
        CancellationToken cancellationToken)
    {
        var result = await companyService.UpdateCurrentCompanyAsync(request, cancellationToken);
        return Ok(ApiResponse<CompanyDto>.Ok(result, "Company updated."));
    }
}
