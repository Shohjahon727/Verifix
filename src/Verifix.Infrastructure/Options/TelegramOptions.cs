namespace Verifix.Infrastructure.Options;

public class TelegramOptions
{
    public const string SectionName = "Telegram";

    public string? WebhookBaseUrl { get; set; }
}
