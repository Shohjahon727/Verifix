namespace Verifix.Application.DTOs.Ai;

public record AiScanRequest(
    DateOnly From,
    DateOnly To,
    Guid? EmployeeId = null,
    bool PersistResults = true);

public record AiInsightQuery(
    DateOnly? From = null,
    DateOnly? To = null,
    Guid? EmployeeId = null,
    string? InsightType = null,
    string? Category = null,
    string? Severity = null,
    string? Status = null,
    int Page = 1,
    int PageSize = 20);

public record AcknowledgeInsightRequest(string? Notes = null);

public record BurnoutRiskQuery(
    DateOnly? From = null,
    DateOnly? To = null,
    Guid? EmployeeId = null);

public record AiInsightDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string InsightType,
    string Category,
    string Severity,
    string Status,
    string Title,
    string Description,
    decimal Score,
    string? MetadataJson,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    DateTime DetectedAt,
    DateTime? AcknowledgedAt);

public record AiScanResultDto(
    DateOnly From,
    DateOnly To,
    int EmployeesScanned,
    int AnomaliesDetected,
    int BurnoutRisksDetected,
    int InsightsPersisted,
    IReadOnlyList<AiInsightDto> Highlights);

public record BurnoutRiskDto(
    Guid EmployeeId,
    string EmployeeName,
    decimal RiskScore,
    string RiskLevel,
    string Summary,
    IReadOnlyList<string> Factors);
