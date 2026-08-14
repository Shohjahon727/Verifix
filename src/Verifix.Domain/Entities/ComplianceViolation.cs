using Verifix.Domain.Common;
using Verifix.Domain.Enums;

namespace Verifix.Domain.Entities;

public class ComplianceViolation : BaseEntity, ITenantEntity
{
    public Guid CompanyId { get; set; }
    public Guid? EmployeeId { get; set; }
    public ComplianceRuleCode RuleCode { get; set; }
    public ComplianceSeverity Severity { get; set; }
    public ComplianceViolationStatus Status { get; set; } = ComplianceViolationStatus.Open;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public DateOnly? ViolationDate { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
    public string? ResolvedByUserId { get; set; }
    public string? ResolutionNotes { get; set; }

    public Company Company { get; set; } = null!;
    public Employee? Employee { get; set; }
}
