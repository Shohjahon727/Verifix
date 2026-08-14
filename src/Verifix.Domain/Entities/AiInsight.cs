using Verifix.Domain.Common;
using Verifix.Domain.Enums;

namespace Verifix.Domain.Entities;

public class AiInsight : BaseEntity, ITenantEntity
{
    public Guid CompanyId { get; set; }
    public Guid EmployeeId { get; set; }
    public InsightType InsightType { get; set; }
    public InsightCategory Category { get; set; }
    public InsightSeverity Severity { get; set; }
    public InsightStatus Status { get; set; } = InsightStatus.Open;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Score { get; set; }
    public string? MetadataJson { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AcknowledgedAt { get; set; }
    public string? AcknowledgedByUserId { get; set; }
    public string? AcknowledgementNotes { get; set; }

    public Company Company { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
