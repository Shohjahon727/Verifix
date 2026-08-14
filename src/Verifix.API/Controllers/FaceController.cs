using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Face;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/face")]
public class FaceController(IFaceService faceService) : ControllerBase
{
    [HttpPost("enroll/{employeeId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<FaceEnrollmentStatusDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FaceEnrollmentStatusDto>>> Enroll(
        Guid employeeId,
        [FromBody] EnrollFaceRequest request,
        [FromServices] IValidator<EnrollFaceRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await faceService.EnrollAsync(employeeId, request, cancellationToken);
        return Ok(ApiResponse<FaceEnrollmentStatusDto>.Ok(result, "Face enrolled."));
    }

    [HttpPost("verify")]
    [ProducesResponseType(typeof(ApiResponse<FaceVerificationResultDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FaceVerificationResultDto>>> Verify(
        [FromBody] VerifyFaceRequest request,
        [FromServices] IValidator<VerifyFaceRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await faceService.VerifyAsync(request, cancellationToken);
        return Ok(ApiResponse<FaceVerificationResultDto>.Ok(result));
    }

    [HttpGet("status/{employeeId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<FaceEnrollmentStatusDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FaceEnrollmentStatusDto>>> GetStatus(
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        var result = await faceService.GetStatusAsync(employeeId, cancellationToken);
        return Ok(ApiResponse<FaceEnrollmentStatusDto>.Ok(result));
    }

    [HttpDelete("enroll/{employeeId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> DeleteEnrollment(
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        await faceService.DeleteEnrollmentAsync(employeeId, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Face enrollment removed."));
    }
}
