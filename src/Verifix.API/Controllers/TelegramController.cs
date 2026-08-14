using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Verifix.Application.Common;
using Verifix.Application.DTOs.Integrations;
using Verifix.Application.Interfaces.Services;

namespace Verifix.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/integrations/telegram")]
public class TelegramController(ITelegramIntegrationService telegramService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<TelegramSettingsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TelegramSettingsDto>>> GetSettings(CancellationToken cancellationToken)
    {
        var result = await telegramService.GetSettingsAsync(cancellationToken);
        return Ok(ApiResponse<TelegramSettingsDto>.Ok(result));
    }

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<TelegramSettingsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TelegramSettingsDto>>> UpsertSettings(
        [FromBody] UpsertTelegramSettingsRequest request,
        [FromServices] IValidator<UpsertTelegramSettingsRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await telegramService.UpsertSettingsAsync(request, cancellationToken);
        return Ok(ApiResponse<TelegramSettingsDto>.Ok(result, "Telegram settings saved."));
    }

    [HttpPost("test")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> SendTest(CancellationToken cancellationToken)
    {
        await telegramService.SendTestNotificationAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Test notification sent."));
    }

    [AllowAnonymous]
    [HttpPost("webhook/{secret}")]
    [ProducesResponseType(typeof(TelegramWebhookResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TelegramWebhookResponse>> Webhook(
        string secret,
        [FromBody] TelegramWebhookUpdate update,
        CancellationToken cancellationToken)
    {
        var result = await telegramService.HandleWebhookAsync(secret, update, cancellationToken);
        return Ok(result);
    }
}
