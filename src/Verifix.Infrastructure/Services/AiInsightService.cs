using System.Text.Json;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Ai;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Utilities;

namespace Verifix.Infrastructure.Services;

public class AiInsightService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService,
    IMapper mapper) : IAiInsightService
{
    public async Task<AiScanResultDto> ScanAsync(
        AiScanRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureManager();
        var companyId = tenantContext.CompanyId!.Value;

        var employees = await ResolveEmployeesAsync(request.EmployeeId, cancellationToken);
        var employeeIds = employees.Select(e => e.Id).ToList();

        var fromUtc = request.From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = request.To.ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc);

        var attendanceLogs = await dbContext.AttendanceLogs
            .AsNoTracking()
            .Where(a => employeeIds.Contains(a.EmployeeId))
            .Where(a => a.Timestamp >= fromUtc && a.Timestamp <= toUtc)
            .ToListAsync(cancellationToken);

        var allCompanyLogs = await dbContext.AttendanceLogs
            .AsNoTracking()
            .Where(a => a.Timestamp >= fromUtc && a.Timestamp <= toUtc)
            .ToListAsync(cancellationToken);

        var approvedLeave = await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(l => employeeIds.Contains(l.EmployeeId))
            .Where(l => l.Status == LeaveRequestStatus.Approved)
            .Where(l => l.StartDate <= request.To && l.EndDate >= request.From)
            .ToListAsync(cancellationToken);

        var leaveBalances = await dbContext.LeaveBalances
            .AsNoTracking()
            .Where(b => employeeIds.Contains(b.EmployeeId))
            .ToListAsync(cancellationToken);

        var detectedInsights = new List<AiInsight>();
        var burnoutCount = 0;
        var anomalyCount = 0;

        foreach (var employee in employees)
        {
            var employeeLogs = attendanceLogs.Where(l => l.EmployeeId == employee.Id).ToList();
            var employeeLeave = approvedLeave.Where(l => l.EmployeeId == employee.Id).ToList();
            var employeeBalances = leaveBalances.Where(b => b.EmployeeId == employee.Id).ToList();

            var anomalies = AttendanceAnomalyDetector.Detect(
                employee,
                request.From,
                request.To,
                employeeLogs,
                allCompanyLogs,
                employeeLeave);

            foreach (var anomaly in anomalies)
            {
                anomalyCount++;
                detectedInsights.Add(CreateInsight(
                    companyId,
                    employee,
                    InsightType.Anomaly,
                    anomaly.Category,
                    anomaly.Severity,
                    anomaly.Title,
                    anomaly.Description,
                    anomaly.Score,
                    AttendanceAnomalyDetector.SerializeMetadata(anomaly.Metadata),
                    request.From,
                    request.To));
            }

            var burnout = BurnoutRiskAnalyzer.Analyze(
                employee,
                request.From,
                request.To,
                employeeLogs,
                employeeLeave,
                employeeBalances);

            if (burnout.RiskScore >= 31)
            {
                burnoutCount++;
                detectedInsights.Add(CreateInsight(
                    companyId,
                    employee,
                    InsightType.BurnoutRisk,
                    InsightCategory.BurnoutRisk,
                    burnout.Severity,
                    $"Burnout xavfi: {burnout.RiskLevel}",
                    burnout.Summary,
                    burnout.RiskScore,
                    JsonSerializer.Serialize(new { factors = burnout.Factors }),
                    request.From,
                    request.To));
            }
        }

        var persisted = 0;
        if (request.PersistResults)
        {
            persisted = await PersistInsightsAsync(
                companyId,
                request.From,
                request.To,
                detectedInsights,
                cancellationToken);
        }

        var highlights = detectedInsights
            .OrderByDescending(i => i.Score)
            .ThenByDescending(i => i.Severity)
            .Take(10)
            .Select(i => MapInsight(i, employees))
            .ToList();

        return new AiScanResultDto(
            request.From,
            request.To,
            employees.Count,
            anomalyCount,
            burnoutCount,
            persisted,
            highlights);
    }

    public async Task<PagedResult<AiInsightDto>> GetInsightsAsync(
        AiInsightQuery query,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var insightsQuery = dbContext.AiInsights
            .AsNoTracking()
            .Include(i => i.Employee)
            .AsQueryable();

        insightsQuery = ApplyEmployeeScope(insightsQuery);
        insightsQuery = ApplyInsightFilters(insightsQuery, query);

        var totalCount = await insightsQuery.CountAsync(cancellationToken);
        var items = await insightsQuery
            .OrderByDescending(i => i.DetectedAt)
            .ThenByDescending(i => i.Score)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AiInsightDto>
        {
            Items = items.Select(i => mapper.Map<AiInsightDto>(i)).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<AiInsightDto> GetInsightByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var insight = await dbContext.AiInsights
            .AsNoTracking()
            .Include(i => i.Employee)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException("AI insight not found.");

        await EnsureInsightAccessAsync(insight.EmployeeId, cancellationToken);
        return mapper.Map<AiInsightDto>(insight);
    }

    public async Task<AiInsightDto> AcknowledgeAsync(
        Guid id,
        AcknowledgeInsightRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureManager();

        var insight = await dbContext.AiInsights
            .Include(i => i.Employee)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException("AI insight not found.");

        if (insight.Status != InsightStatus.Open)
        {
            throw new AppException("Only open insights can be acknowledged.", 400);
        }

        insight.Status = InsightStatus.Acknowledged;
        insight.AcknowledgedAt = DateTime.UtcNow;
        insight.AcknowledgedByUserId = currentUserService.UserId;
        insight.AcknowledgementNotes = request.Notes;

        await dbContext.SaveChangesAsync(cancellationToken);
        return mapper.Map<AiInsightDto>(insight);
    }

    public async Task<IReadOnlyList<BurnoutRiskDto>> GetBurnoutRisksAsync(
        BurnoutRiskQuery query,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var from = query.From ?? DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-30);
        var to = query.To ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var employees = await ResolveEmployeesAsync(query.EmployeeId, cancellationToken);
        var employeeIds = employees.Select(e => e.Id).ToList();

        var fromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = to.ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc);

        var attendanceLogs = await dbContext.AttendanceLogs
            .AsNoTracking()
            .Where(a => employeeIds.Contains(a.EmployeeId))
            .Where(a => a.Timestamp >= fromUtc && a.Timestamp <= toUtc)
            .ToListAsync(cancellationToken);

        var approvedLeave = await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(l => employeeIds.Contains(l.EmployeeId))
            .Where(l => l.Status == LeaveRequestStatus.Approved)
            .Where(l => l.StartDate <= to && l.EndDate >= from)
            .ToListAsync(cancellationToken);

        var leaveBalances = await dbContext.LeaveBalances
            .AsNoTracking()
            .Where(b => employeeIds.Contains(b.EmployeeId))
            .ToListAsync(cancellationToken);

        return employees
            .Select(employee =>
            {
                var assessment = BurnoutRiskAnalyzer.Analyze(
                    employee,
                    from,
                    to,
                    attendanceLogs.Where(l => l.EmployeeId == employee.Id).ToList(),
                    approvedLeave.Where(l => l.EmployeeId == employee.Id).ToList(),
                    leaveBalances.Where(b => b.EmployeeId == employee.Id).ToList());

                return new BurnoutRiskDto(
                    employee.Id,
                    employee.FullName,
                    assessment.RiskScore,
                    assessment.RiskLevel,
                    assessment.Summary,
                    assessment.Factors);
            })
            .OrderByDescending(r => r.RiskScore)
            .ToList();
    }

    private async Task<int> PersistInsightsAsync(
        Guid companyId,
        DateOnly from,
        DateOnly to,
        IReadOnlyList<AiInsight> detectedInsights,
        CancellationToken cancellationToken)
    {
        var existingOpen = await dbContext.AiInsights
            .Where(i => i.CompanyId == companyId)
            .Where(i => i.Status == InsightStatus.Open)
            .Where(i => i.PeriodStart == from && i.PeriodEnd == to)
            .ToListAsync(cancellationToken);

        var persisted = 0;
        foreach (var insight in detectedInsights)
        {
            var duplicate = existingOpen.Any(e =>
                e.EmployeeId == insight.EmployeeId &&
                e.Category == insight.Category &&
                e.InsightType == insight.InsightType);

            if (duplicate)
            {
                continue;
            }

            dbContext.Add(insight);
            persisted++;
        }

        if (persisted > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return persisted;
    }

    private static AiInsight CreateInsight(
        Guid companyId,
        Employee employee,
        InsightType insightType,
        InsightCategory category,
        InsightSeverity severity,
        string title,
        string description,
        decimal score,
        string? metadataJson,
        DateOnly periodStart,
        DateOnly periodEnd) =>
        new()
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            EmployeeId = employee.Id,
            InsightType = insightType,
            Category = category,
            Severity = severity,
            Status = InsightStatus.Open,
            Title = title,
            Description = description,
            Score = score,
            MetadataJson = metadataJson,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            DetectedAt = DateTime.UtcNow
        };

    private static AiInsightDto MapInsight(AiInsight insight, IReadOnlyList<Employee> employees)
    {
        var employee = employees.FirstOrDefault(e => e.Id == insight.EmployeeId);
        return new AiInsightDto(
            insight.Id,
            insight.EmployeeId,
            employee?.FullName ?? string.Empty,
            insight.InsightType.ToString(),
            insight.Category.ToString(),
            insight.Severity.ToString(),
            insight.Status.ToString(),
            insight.Title,
            insight.Description,
            insight.Score,
            insight.MetadataJson,
            insight.PeriodStart,
            insight.PeriodEnd,
            insight.DetectedAt,
            insight.AcknowledgedAt);
    }

    private async Task<List<Employee>> ResolveEmployeesAsync(
        Guid? employeeId,
        CancellationToken cancellationToken)
    {
        if (employeeId.HasValue)
        {
            var employee = await dbContext.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == employeeId.Value, cancellationToken)
                ?? throw new NotFoundException("Employee not found.");

            return [employee];
        }

        return await dbContext.Employees
            .AsNoTracking()
            .Where(e => e.Status == EmployeeStatus.Active)
            .ToListAsync(cancellationToken);
    }

    private IQueryable<AiInsight> ApplyEmployeeScope(IQueryable<AiInsight> query)
    {
        if (RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            return query;
        }

        return query.Where(i =>
            i.Employee.UserId == currentUserService.UserId);
    }

    private static IQueryable<AiInsight> ApplyInsightFilters(
        IQueryable<AiInsight> query,
        AiInsightQuery filter)
    {
        if (filter.From.HasValue)
        {
            query = query.Where(i => i.PeriodEnd >= filter.From.Value);
        }

        if (filter.To.HasValue)
        {
            query = query.Where(i => i.PeriodStart <= filter.To.Value);
        }

        if (filter.EmployeeId.HasValue)
        {
            query = query.Where(i => i.EmployeeId == filter.EmployeeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.InsightType) &&
            Enum.TryParse<InsightType>(filter.InsightType, true, out var insightType))
        {
            query = query.Where(i => i.InsightType == insightType);
        }

        if (!string.IsNullOrWhiteSpace(filter.Category) &&
            Enum.TryParse<InsightCategory>(filter.Category, true, out var category))
        {
            query = query.Where(i => i.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(filter.Severity) &&
            Enum.TryParse<InsightSeverity>(filter.Severity, true, out var severity))
        {
            query = query.Where(i => i.Severity == severity);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            Enum.TryParse<InsightStatus>(filter.Status, true, out var status))
        {
            query = query.Where(i => i.Status == status);
        }

        return query;
    }

    private async Task EnsureInsightAccessAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        if (RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            return;
        }

        var ownEmployee = await dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == currentUserService.UserId, cancellationToken);

        if (ownEmployee is null || ownEmployee.Id != employeeId)
        {
            throw new ForbiddenException("You can only view your own AI insights.");
        }
    }

    private void EnsureManager()
    {
        EnsureTenant();
        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            throw new ForbiddenException("Only managers can run AI scans.");
        }
    }

    private void EnsureTenant() =>
        _ = tenantContext.CompanyId ?? throw new ForbiddenException("Company context is required.");
}
