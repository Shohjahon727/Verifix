namespace Verifix.Application.DTOs.Integrations;

public record TelegramSettingsDto(
    bool IsConfigured,
    bool IsEnabled,
    string? ChatId,
    bool NotifyOnCheckIn,
    bool NotifyOnCheckOut,
    bool NotifyOnLeaveRequest,
    string? WebhookUrl);

public record UpsertTelegramSettingsRequest(
    string BotToken,
    string ChatId,
    bool IsEnabled,
    bool NotifyOnCheckIn = true,
    bool NotifyOnCheckOut = false,
    bool NotifyOnLeaveRequest = true);

public record TelegramWebhookUpdate(
    long UpdateId,
    TelegramMessage? Message);

public record TelegramMessage(
    long MessageId,
    TelegramChat Chat,
    string? Text);

public record TelegramChat(
    long Id,
    string? Type);

public record TelegramWebhookResponse(bool Ok, string Message);
