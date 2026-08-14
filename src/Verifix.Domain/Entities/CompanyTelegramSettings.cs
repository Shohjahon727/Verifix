using Verifix.Domain.Common;

namespace Verifix.Domain.Entities;

public class CompanyTelegramSettings : BaseEntity, ITenantEntity
{
    public Guid CompanyId { get; set; }
    public string BotToken { get; set; } = string.Empty;
    public string ChatId { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public bool NotifyOnCheckIn { get; set; } = true;
    public bool NotifyOnCheckOut { get; set; }
    public bool NotifyOnLeaveRequest { get; set; } = true;

    public Company Company { get; set; } = null!;
}
