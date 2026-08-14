using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Compliance;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Options;
using Verifix.Infrastructure.Utilities;

namespace Verifix.Infrastructure.Services;

public class ComplianceService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService,
    IMapper mapper,
    ICacheService cacheService,
    IOptions<CacheOptions> cacheOptions) : IComplianceService
{
    public async Task<ComplianceAuditResultDto> RunAuditAsync(
        ComplianceAuditRequest request,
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

        var shifts = await dbContext.Shifts
            .AsNoTracking()
            .Where(s => employeeIds.Contains(s.EmployeeId))
            .Where(s => s.ScheduledStart <= toUtc && s.ScheduledEnd >= fromUtc)
            .ToListAsync(cancellationToken);

        var leaveBalances = await dbContext.LeaveBalances
            .AsNoTracking()
            .Where(b => employeeIds.Contains(b.EmployeeId))
            .ToListAsync(cancellationToken);

        var payrollRecords = await dbContext.PayrollRecords
            .AsNoTracking()
            .Where(p => employeeIds.Contains(p.EmployeeId))
            .Where(p => p.PeriodStart <= request.To && p.PeriodEnd >= request.From)
            .ToListAsync(cancellationToken);

        var detectedViolations = new List<ComplianceViolation>();
        var warnings = 0;
        var critical = 0;

        foreach (var employee in employees)
        {
            var violations = UzbekistanLaborComplianceChecker.AuditEmployee(
                employee,
                request.From,
                request.To,
                attendanceLogs.Where(l => l.EmployeeId == employee.Id).ToList(),
                shifts.Where(s => s.EmployeeId == employee.Id).ToList(),
                leaveBalances.Where(b => b.EmployeeId == employee.Id).ToList(),
                payrollRecords.Where(p => p.EmployeeId == employee.Id).ToList());

            foreach (var violation in violations)
            {
                if (violation.Severity == ComplianceSeverity.Warning)
                {
                    warnings++;
                }
                else if (violation.Severity == ComplianceSeverity.Critical)
                {
                    critical++;
                }

                detectedViolations.Add(new ComplianceViolation
                {
                    Id = Guid.NewGuid(),
                    CompanyId = companyId,
                    EmployeeId = violation.EmployeeId,
                    RuleCode = violation.RuleCode,
                    Severity = violation.Severity,
                    Status = ComplianceViolationStatus.Open,
                    Title = violation.Title,
                    Description = violation.Description,
                    Recommendation = violation.Recommendation,
                    RelatedEntityType = violation.RelatedEntityType,
                    RelatedEntityId = violation.RelatedEntityId,
                    ViolationDate = violation.ViolationDate,
                    PeriodStart = request.From,
                    PeriodEnd = request.To,
                    DetectedAt = DateTime.UtcNow
                });
            }
        }

        var persisted = 0;
        if (request.PersistResults)
        {
            persisted = await PersistViolationsAsync(
                companyId,
                request.From,
                request.To,
                detectedViolations,
                cancellationToken);
        }

        var highlights = detectedViolations
            .OrderByDescending(v => v.Severity)
            .ThenBy(v => v.DetectedAt)
            .Take(10)
            .Select(v => mapper.Map<ComplianceViolationDto>(v))
            .ToList();

        return new ComplianceAuditResultDto(
            request.From,
            request.To,
            employees.Count,
            detectedViolations.Count,
            warnings,
            critical,
            persisted,
            highlights);
    }

    public async Task<PagedResult<ComplianceViolationDto>> GetViolationsAsync(
        ComplianceViolationQuery query,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var violationsQuery = dbContext.ComplianceViolations
            .AsNoTracking()
            .Include(v => v.Employee)
            .AsQueryable();

        violationsQuery = ApplyEmployeeScope(violationsQuery);
        violationsQuery = ApplyViolationFilters(violationsQuery, query);

        var totalCount = await violationsQuery.CountAsync(cancellationToken);
        var items = await violationsQuery
            .OrderByDescending(v => v.DetectedAt)
            .ThenByDescending(v => v.Severity)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ComplianceViolationDto>
        {
            Items = items.Select(v => mapper.Map<ComplianceViolationDto>(v)).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ComplianceViolationDto> GetViolationByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var violation = await dbContext.ComplianceViolations
            .AsNoTracking()
            .Include(v => v.Employee)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new NotFoundException("Compliance violation not found.");

        await EnsureViolationAccessAsync(violation.EmployeeId, cancellationToken);
        return mapper.Map<ComplianceViolationDto>(violation);
    }

    public async Task<ComplianceViolationDto> ResolveAsync(
        Guid id,
        ResolveComplianceViolationRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureManager();

        var violation = await dbContext.ComplianceViolations
            .Include(v => v.Employee)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new NotFoundException("Compliance violation not found.");

        if (violation.Status != ComplianceViolationStatus.Open)
        {
            throw new AppException("Only open violations can be resolved.", 400);
        }

        violation.Status = ComplianceViolationStatus.Resolved;
        violation.ResolvedAt = DateTime.UtcNow;
        violation.ResolvedByUserId = currentUserService.UserId;
        violation.ResolutionNotes = request.Notes;

        await dbContext.SaveChangesAsync(cancellationToken);
        return mapper.Map<ComplianceViolationDto>(violation);
    }

    public async Task<ComplianceSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        EnsureManager();

        var companyId = tenantContext.CompanyId!.Value;
        var cacheKey = $"compliance:summary:{companyId}";
        var expiry = TimeSpan.FromMinutes(cacheOptions.Value.ComplianceSummaryExpirationMinutes);

        return await cacheService.GetOrSetAsync(
            cacheKey,
            () => BuildSummaryAsync(cancellationToken),
            expiry,
            cancellationToken);
    }

    private async Task<ComplianceSummaryDto> BuildSummaryAsync(CancellationToken cancellationToken)
    {
        var openViolations = await dbContext.ComplianceViolations
            .AsNoTracking()
            .Where(v => v.Status == ComplianceViolationStatus.Open)
            .ToListAsync(cancellationToken);

        var monthStart = new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var resolvedThisMonth = await dbContext.ComplianceViolations
            .AsNoTracking()
            .CountAsync(v =>
                v.Status == ComplianceViolationStatus.Resolved &&
                v.ResolvedAt >= monthStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                cancellationToken);

        var byRule = openViolations
            .GroupBy(v => v.RuleCode)
            .Select(g => new ComplianceRuleSummaryDto(
                g.Key.ToString(),
                g.Count(v => v.Status == ComplianceViolationStatus.Open),
                0))
            .OrderByDescending(r => r.OpenCount)
            .ToList();

        return new ComplianceSummaryDto(
            openViolations.Count(v => v.Severity == ComplianceSeverity.Violation),
            openViolations.Count(v => v.Severity == ComplianceSeverity.Warning),
            openViolations.Count(v => v.Severity == ComplianceSeverity.Critical),
            resolvedThisMonth,
            byRule);
    }

    private async Task<int> PersistViolationsAsync(
        Guid companyId,
        DateOnly from,
        DateOnly to,
        IReadOnlyList<ComplianceViolation> detectedViolations,
        CancellationToken cancellationToken)
    {
        var existingOpen = await dbContext.ComplianceViolations
            .Where(v => v.CompanyId == companyId)
            .Where(v => v.Status == ComplianceViolationStatus.Open)
            .Where(v => v.PeriodStart == from && v.PeriodEnd == to)
            .ToListAsync(cancellationToken);

        var persisted = 0;
        foreach (var violation in detectedViolations)
        {
            var duplicate = existingOpen.Any(e =>
                e.EmployeeId == violation.EmployeeId &&
                e.RuleCode == violation.RuleCode &&
                e.ViolationDate == violation.ViolationDate &&
                e.RelatedEntityId == violation.RelatedEntityId);

            if (duplicate)
            {
                continue;
            }

            dbContext.Add(violation);
            persisted++;
        }

        if (persisted > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return persisted;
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

    private IQueryable<ComplianceViolation> ApplyEmployeeScope(IQueryable<ComplianceViolation> query)
    {
        if (RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            return query;
        }

        return query.Where(v =>
            v.Employee != null && v.Employee.UserId == currentUserService.UserId);
    }

    private static IQueryable<ComplianceViolation> ApplyViolationFilters(
        IQueryable<ComplianceViolation> query,
        ComplianceViolationQuery filter)
    {
        if (filter.From.HasValue)
        {
            query = query.Where(v => v.PeriodEnd >= filter.From.Value);
        }

        if (filter.To.HasValue)
        {
            query = query.Where(v => v.PeriodStart <= filter.To.Value);
        }

        if (filter.EmployeeId.HasValue)
        {
            query = query.Where(v => v.EmployeeId == filter.EmployeeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.RuleCode) &&
            Enum.TryParse<ComplianceRuleCode>(filter.RuleCode, true, out var ruleCode))
        {
            query = query.Where(v => v.RuleCode == ruleCode);
        }

        if (!string.IsNullOrWhiteSpace(filter.Severity) &&
            Enum.TryParse<ComplianceSeverity>(filter.Severity, true, out var severity))
        {
            query = query.Where(v => v.Severity == severity);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            Enum.TryParse<ComplianceViolationStatus>(filter.Status, true, out var status))
        {
            query = query.Where(v => v.Status == status);
        }

        return query;
    }

    private async Task EnsureViolationAccessAsync(Guid? employeeId, CancellationToken cancellationToken)
    {
        if (RolePolicy.CanManageWorkforce(tenantContext.Role) || !employeeId.HasValue)
        {
            return;
        }

        var ownEmployee = await dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == currentUserService.UserId, cancellationToken);

        if (ownEmployee is null || ownEmployee.Id != employeeId.Value)
        {
            throw new ForbiddenException("You can only view your own compliance violations.");
        }
    }

    private void EnsureManager()
    {
        EnsureTenant();
        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            throw new ForbiddenException("Only managers can run compliance audits.");
        }
    }

    private void EnsureTenant() =>
        _ = tenantContext.CompanyId ?? throw new ForbiddenException("Company context is required.");
}
