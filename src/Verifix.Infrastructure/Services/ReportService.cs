using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Reports;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Options;
using Verifix.Infrastructure.Utilities;

namespace Verifix.Infrastructure.Services;

public class ReportService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService,
    ICacheService cacheService,
    IOptions<CacheOptions> cacheOptions) : IReportService
{
    public async Task<PagedResult<AttendanceDailyReportDto>> GetDailyAttendanceAsync(
        AttendanceReportQuery query,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var employeeIds = await ResolveEmployeeIdsAsync(query.EmployeeId, cancellationToken);

        var fromUtc = query.From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = query.To.ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc);

        var attendanceLogs = await dbContext.AttendanceLogs
            .AsNoTracking()
            .Where(a => employeeIds.Contains(a.EmployeeId))
            .Where(a => a.Timestamp >= fromUtc && a.Timestamp <= toUtc)
            .ToListAsync(cancellationToken);

        var employees = await dbContext.Employees
            .AsNoTracking()
            .Where(e => employeeIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, cancellationToken);

        var approvedLeave = await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(l => employeeIds.Contains(l.EmployeeId))
            .Where(l => l.Status == LeaveRequestStatus.Approved)
            .Where(l => l.StartDate <= query.To && l.EndDate >= query.From)
            .ToListAsync(cancellationToken);

        var rows = new List<AttendanceDailyReportDto>();
        foreach (var employeeId in employeeIds)
        {
            if (!employees.TryGetValue(employeeId, out var employee))
            {
                continue;
            }

            foreach (var date in AttendanceReportHelper.EnumerateDates(query.From, query.To))
            {
                var dayLogs = attendanceLogs
                    .Where(l => l.EmployeeId == employeeId && DateOnly.FromDateTime(l.Timestamp) == date)
                    .ToList();

                var isOnLeave = approvedLeave.Any(l =>
                    l.EmployeeId == employeeId && date >= l.StartDate && date <= l.EndDate);

                var isWorkDay = date.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday;
                var checkIn = dayLogs.FirstOrDefault(l => l.Type == AttendanceType.CheckIn)?.Timestamp;
                var checkOut = dayLogs.LastOrDefault(l => l.Type == AttendanceType.CheckOut)?.Timestamp;

                rows.Add(new AttendanceDailyReportDto(
                    employeeId,
                    employee.FullName,
                    date,
                    checkIn,
                    checkOut,
                    AttendanceReportHelper.CalculateWorkedHours(dayLogs),
                    AttendanceReportHelper.CalculateBreakHours(dayLogs),
                    AttendanceReportHelper.ResolveDayStatus(dayLogs, isOnLeave, isWorkDay),
                    dayLogs.Any(l => l.IsWithinGeofence)));
            }
        }

        var ordered = rows.OrderByDescending(r => r.Date).ThenBy(r => r.EmployeeName).ToList();
        var totalCount = ordered.Count;

        return new PagedResult<AttendanceDailyReportDto>
        {
            Items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<AttendanceSummaryReportDto> GetAttendanceSummaryAsync(
        AttendanceReportQuery query,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var employeeIds = await ResolveEmployeeIdsAsync(query.EmployeeId, cancellationToken);
        if (employeeIds.Count != 1)
        {
            throw new AppException("Summary report requires a single employeeId.", 400);
        }

        var employeeId = employeeIds[0];
        var employee = await dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken)
            ?? throw new NotFoundException("Employee not found.");

        var daily = await GetDailyAttendanceAsync(
            query with { Page = 1, PageSize = 1000 },
            cancellationToken);

        var workDays = AttendanceReportHelper.CountWorkDays(query.From, query.To);
        var presentDays = daily.Items.Count(d => d.Status is "Present" or "Partial");
        var absentDays = daily.Items.Count(d => d.Status == "Absent");
        var leaveDays = daily.Items.Count(d => d.Status == "OnLeave");
        var totalHours = daily.Items.Sum(d => d.WorkedHours);
        var lateArrivals = daily.Items.Count(d => AttendanceReportHelper.IsLateArrival(d.CheckIn));
        var earlyDepartures = daily.Items.Count(d => AttendanceReportHelper.IsEarlyDeparture(d.CheckOut));

        return new AttendanceSummaryReportDto(
            employeeId,
            employee.FullName,
            query.From,
            query.To,
            workDays,
            presentDays,
            absentDays,
            leaveDays,
            totalHours,
            presentDays > 0 ? Math.Round(totalHours / presentDays, 2) : 0,
            lateArrivals,
            earlyDepartures);
    }

    public async Task<DashboardReportDto> GetDashboardAsync(
        DateOnly? date,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var companyId = tenantContext.CompanyId!.Value;
        var cacheKey = $"dashboard:{companyId}:{targetDate:yyyy-MM-dd}";
        var expiry = TimeSpan.FromMinutes(cacheOptions.Value.DashboardExpirationMinutes);

        return await cacheService.GetOrSetAsync(
            cacheKey,
            () => BuildDashboardAsync(targetDate, cancellationToken),
            expiry,
            cancellationToken);
    }

    private async Task<DashboardReportDto> BuildDashboardAsync(
        DateOnly targetDate,
        CancellationToken cancellationToken)
    {
        var fromUtc = targetDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = targetDate.ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc);

        var activeEmployees = await dbContext.Employees
            .AsNoTracking()
            .Where(e => e.Status == EmployeeStatus.Active)
            .ToListAsync(cancellationToken);

        var employeeIds = activeEmployees.Select(e => e.Id).ToList();
        var todayLogs = await dbContext.AttendanceLogs
            .AsNoTracking()
            .Where(a => employeeIds.Contains(a.EmployeeId))
            .Where(a => a.Timestamp >= fromUtc && a.Timestamp <= toUtc)
            .Include(a => a.Employee)
            .ToListAsync(cancellationToken);

        var onLeaveToday = await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(l => employeeIds.Contains(l.EmployeeId))
            .Where(l => l.Status == LeaveRequestStatus.Approved)
            .Where(l => l.StartDate <= targetDate && l.EndDate >= targetDate)
            .Select(l => l.EmployeeId)
            .Distinct()
            .CountAsync(cancellationToken);

        var presentIds = todayLogs
            .Where(l => l.Type == AttendanceType.CheckIn)
            .Select(l => l.EmployeeId)
            .Distinct()
            .ToHashSet();

        var presentToday = presentIds.Count;
        var totalEmployees = activeEmployees.Count;
        var absentToday = Math.Max(0, totalEmployees - presentToday - onLeaveToday);
        var lateToday = todayLogs
            .Where(l => l.Type == AttendanceType.CheckIn)
            .Count(l => AttendanceReportHelper.IsLateArrival(l.Timestamp));

        var attendanceRate = totalEmployees > 0
            ? Math.Round((double)presentToday / totalEmployees * 100, 1)
            : 0;

        var recentCheckIns = todayLogs
            .Where(l => l.Type == AttendanceType.CheckIn)
            .OrderByDescending(l => l.Timestamp)
            .Take(10)
            .Select(l => new RecentAttendanceDto(
                l.EmployeeId,
                l.Employee.FullName,
                l.Type.ToString(),
                l.Timestamp,
                l.IsWithinGeofence))
            .ToList();

        return new DashboardReportDto(
            targetDate,
            totalEmployees,
            presentToday,
            absentToday,
            onLeaveToday,
            lateToday,
            attendanceRate,
            recentCheckIns);
    }

    private async Task<List<Guid>> ResolveEmployeeIdsAsync(
        Guid? employeeId,
        CancellationToken cancellationToken)
    {
        if (employeeId.HasValue)
        {
            if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
            {
                var ownEmployee = await dbContext.Employees
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.UserId == currentUserService.UserId, cancellationToken);

                if (ownEmployee is null || ownEmployee.Id != employeeId.Value)
                {
                    throw new ForbiddenException("You can only view your own reports.");
                }
            }

            return [employeeId.Value];
        }

        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            var ownEmployee = await dbContext.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == currentUserService.UserId, cancellationToken)
                ?? throw new NotFoundException("Employee profile not found.");

            return [ownEmployee.Id];
        }

        return await dbContext.Employees
            .AsNoTracking()
            .Where(e => e.Status == EmployeeStatus.Active)
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);
    }

    private void EnsureTenant() =>
        _ = tenantContext.CompanyId ?? throw new ForbiddenException("Company context is required.");
}
