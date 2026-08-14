namespace Verifix.Application.DTOs.Compliance;

public record ComplianceAuditRequest(
    DateOnly From,
    DateOnly To,
    Guid? EmployeeId = null,
    bool PersistResults = true);

public record ComplianceViolationQuery(
    DateOnly? From = null,
    DateOnly? To = null,
    Guid? EmployeeId = null,
    string? RuleCode = null,
    string? Severity = null,
    string? Status = null,
    int Page = 1,
    int PageSize = 20);

public record ResolveComplianceViolationRequest(string? Notes = null);

public record ComplianceViolationDto(
    Guid Id,
    Guid? EmployeeId,
    string? EmployeeName,
    string RuleCode,
    string Severity,
    string Status,
    string Title,
    string Description,
    string Recommendation,
    string? RelatedEntityType,
    Guid? RelatedEntityId,
    DateOnly? ViolationDate,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    DateTime DetectedAt,
    DateTime? ResolvedAt);

public record ComplianceAuditResultDto(
    DateOnly From,
    DateOnly To,
    int EmployeesAudited,
    int ViolationsFound,
    int WarningsFound,
    int CriticalFound,
    int ViolationsPersisted,
    IReadOnlyList<ComplianceViolationDto> Highlights);

public record ComplianceSummaryDto(
    int OpenViolations,
    int OpenWarnings,
    int OpenCritical,
    int ResolvedThisMonth,
    IReadOnlyList<ComplianceRuleSummaryDto> ByRule);

public record ComplianceRuleSummaryDto(
    string RuleCode,
    int OpenCount,
    int ResolvedCount);
