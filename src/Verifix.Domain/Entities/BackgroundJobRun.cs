using Verifix.Domain.Common;
using Verifix.Domain.Enums;

namespace Verifix.Domain.Entities;

public class BackgroundJobRun : BaseEntity, ITenantEntity
{
    public Guid CompanyId { get; set; }
    public BackgroundJobType JobType { get; set; }
    public BackgroundJobStatus Status { get; set; } = BackgroundJobStatus.Pending;
    public string? PayloadJson { get; set; }
    public string? ResultJson { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? TriggeredByUserId { get; set; }
    public bool IsRecurring { get; set; }

    public Company Company { get; set; } = null!;
}
