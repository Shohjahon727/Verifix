using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Integrations;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Domain.Entities;
using Verifix.Infrastructure.Options;

namespace Verifix.Infrastructure.Services;

public class TelegramIntegrationService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    IHttpClientFactory httpClientFactory,
    IOptions<TelegramOptions> telegramOptions,
    ILogger<TelegramIntegrationService> logger) : ITelegramIntegrationService
{
    public async Task<TelegramSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        var companyId = EnsureManager();
        var settings = await GetSettingsEntityAsync(companyId, cancellationToken);

        if (settings is null)
        {
            return new TelegramSettingsDto(false, false, null, true, false, true, BuildWebhookUrl(null));
        }

        return new TelegramSettingsDto(
            true,
            settings.IsEnabled,
            settings.ChatId,
            settings.NotifyOnCheckIn,
            settings.NotifyOnCheckOut,
            settings.NotifyOnLeaveRequest,
            BuildWebhookUrl(settings.WebhookSecret));
    }

    public async Task<TelegramSettingsDto> UpsertSettingsAsync(
        UpsertTelegramSettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        var companyId = EnsureManager();
        var settings = await dbContext.TelegramSettings
            .FirstOrDefaultAsync(s => s.CompanyId == companyId, cancellationToken);

        if (settings is null)
        {
            settings = new CompanyTelegramSettings
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                WebhookSecret = GenerateWebhookSecret()
            };
            dbContext.Add(settings);
        }

        settings.BotToken = request.BotToken.Trim();
        settings.ChatId = request.ChatId.Trim();
        settings.IsEnabled = request.IsEnabled;
        settings.NotifyOnCheckIn = request.NotifyOnCheckIn;
        settings.NotifyOnCheckOut = request.NotifyOnCheckOut;
        settings.NotifyOnLeaveRequest = request.NotifyOnLeaveRequest;

        if (string.IsNullOrWhiteSpace(settings.WebhookSecret))
        {
            settings.WebhookSecret = GenerateWebhookSecret();
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new TelegramSettingsDto(
            true,
            settings.IsEnabled,
            settings.ChatId,
            settings.NotifyOnCheckIn,
            settings.NotifyOnCheckOut,
            settings.NotifyOnLeaveRequest,
            BuildWebhookUrl(settings.WebhookSecret));
    }

    public async Task<TelegramWebhookResponse> HandleWebhookAsync(
        string secret,
        TelegramWebhookUpdate update,
        CancellationToken cancellationToken = default)
    {
        var settings = await dbContext.TelegramSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.WebhookSecret == secret && s.IsEnabled, cancellationToken);

        if (settings is null)
        {
            return new TelegramWebhookResponse(false, "Invalid webhook secret.");
        }

        var text = update.Message?.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            return new TelegramWebhookResponse(true, "Ignored empty message.");
        }

        if (text.Equals("/start", StringComparison.OrdinalIgnoreCase))
        {
            await SendMessageAsync(settings, "Verifix bot ulandi. Bildirishnomalar shu chatga yuboriladi.", cancellationToken);
            return new TelegramWebhookResponse(true, "Start command handled.");
        }

        if (text.Equals("/status", StringComparison.OrdinalIgnoreCase))
        {
            await SendMessageAsync(settings, "Verifix bot faol.", cancellationToken);
            return new TelegramWebhookResponse(true, "Status command handled.");
        }

        return new TelegramWebhookResponse(true, "Message received.");
    }

    public async Task SendTestNotificationAsync(CancellationToken cancellationToken = default)
    {
        var companyId = EnsureManager();
        var settings = await GetSettingsEntityAsync(companyId, cancellationToken)
            ?? throw new AppException("Telegram is not configured for this company.", 400);

        if (!settings.IsEnabled)
        {
            throw new AppException("Telegram notifications are disabled.", 400);
        }

        await SendMessageAsync(settings, "Verifix test bildirishnomasi muvaffaqiyatli yuborildi.", cancellationToken);
    }

    public async Task NotifyAttendanceAsync(
        Guid employeeId,
        string type,
        DateTime timestamp,
        CancellationToken cancellationToken = default)
    {
        var companyId = tenantContext.CompanyId;
        if (companyId is null)
        {
            return;
        }

        var settings = await GetSettingsEntityAsync(companyId.Value, cancellationToken);
        if (settings is null || !settings.IsEnabled)
        {
            return;
        }

        var shouldNotify = type switch
        {
            "CheckIn" => settings.NotifyOnCheckIn,
            "CheckOut" => settings.NotifyOnCheckOut,
            _ => false
        };

        if (!shouldNotify)
        {
            return;
        }

        var employee = await dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken);

        if (employee is null)
        {
            return;
        }

        var message = $"{employee.FullName} — {type} ({timestamp:yyyy-MM-dd HH:mm} UTC)";
        try
        {
            await SendMessageAsync(settings, message, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send Telegram attendance notification for employee {EmployeeId}", employeeId);
        }
    }

    private async Task SendMessageAsync(
        CompanyTelegramSettings settings,
        string text,
        CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient("Telegram");
        var url = $"https://api.telegram.org/bot{settings.BotToken}/sendMessage";
        var payload = new { chat_id = settings.ChatId, text };

        var response = await client.PostAsJsonAsync(url, payload, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new AppException($"Telegram API error: {body}", 502);
        }
    }

    private async Task<CompanyTelegramSettings?> GetSettingsEntityAsync(
        Guid companyId,
        CancellationToken cancellationToken) =>
        await dbContext.TelegramSettings
            .FirstOrDefaultAsync(s => s.CompanyId == companyId, cancellationToken);

    private string BuildWebhookUrl(string? secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            return string.Empty;
        }

        var baseUrl = telegramOptions.Value.WebhookBaseUrl?.TrimEnd('/');
        return string.IsNullOrWhiteSpace(baseUrl)
            ? $"/api/v1/integrations/telegram/webhook/{secret}"
            : $"{baseUrl}/api/v1/integrations/telegram/webhook/{secret}";
    }

    private static string GenerateWebhookSecret() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    private Guid EnsureManager()
    {
        var companyId = tenantContext.CompanyId
            ?? throw new ForbiddenException("Company context is required.");

        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            throw new ForbiddenException("Only managers can manage Telegram integration.");
        }

        return companyId;
    }
}
