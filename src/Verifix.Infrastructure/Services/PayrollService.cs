using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Payroll;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Utilities;

namespace Verifix.Infrastructure.Services;

public class PayrollService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService,
    IMapper mapper) : IPayrollService
{
    public async Task<IReadOnlyList<PayrollRecordDto>> CalculateAsync(
        CalculatePayrollRequest request,
        CancellationToken cancellationToken = default)
    {
        var companyId = EnsureManager();

        var periodStart = new DateOnly(request.Year, request.Month, 1);
        var periodEnd = periodStart.AddMonths(1).AddDays(-1);
        var expectedWorkDays = AttendanceReportHelper.CountWorkDays(periodStart, periodEnd);

        var employeesQuery = dbContext.Employees
            .Where(e => e.Status == EmployeeStatus.Active);

        if (request.EmployeeId.HasValue)
        {
            employeesQuery = employeesQuery.Where(e => e.Id == request.EmployeeId.Value);
        }

        var employees = await employeesQuery.ToListAsync(cancellationToken);
        if (employees.Count == 0)
        {
            throw new NotFoundException("No active employees found for payroll calculation.");
        }

        var fromUtc = periodStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = periodEnd.ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc);

        var attendanceLogs = await dbContext.AttendanceLogs
            .AsNoTracking()
            .Where(a => a.Timestamp >= fromUtc && a.Timestamp <= toUtc)
            .ToListAsync(cancellationToken);

        var approvedLeave = await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(l => l.Status == LeaveRequestStatus.Approved)
            .Where(l => l.StartDate <= periodEnd && l.EndDate >= periodStart)
            .ToListAsync(cancellationToken);

        var existingRecords = await dbContext.PayrollRecords
            .Where(p => p.Year == request.Year && p.Month == request.Month)
            .ToListAsync(cancellationToken);

        var results = new List<PayrollRecordDto>();

        foreach (var employee in employees)
        {
            var existing = existingRecords.FirstOrDefault(p => p.EmployeeId == employee.Id);
            if (existing is not null && !request.Recalculate)
            {
                results.Add(await MapRecordAsync(existing, cancellationToken));
                continue;
            }

            if (existing is not null && existing.Status is PayrollStatus.Approved or PayrollStatus.Paid)
            {
                results.Add(await MapRecordAsync(existing, cancellationToken));
                continue;
            }

            var employeeLogs = attendanceLogs.Where(a => a.EmployeeId == employee.Id).ToList();
            var dates = AttendanceReportHelper.EnumerateDates(periodStart, periodEnd);
            var workedDays = 0;
            double totalWorkedHours = 0;

            foreach (var date in dates)
            {
                if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                {
                    continue;
                }

                var dayLogs = employeeLogs
                    .Where(l => DateOnly.FromDateTime(l.Timestamp) == date)
                    .ToList();

                var isOnLeave = approvedLeave.Any(l =>
                    l.EmployeeId == employee.Id && date >= l.StartDate && date <= l.EndDate);

                if (isOnLeave)
                {
                    continue;
                }

                var workedHours = AttendanceReportHelper.CalculateWorkedHours(dayLogs);
                if (workedHours > 0 || dayLogs.Any(l => l.Type == AttendanceType.CheckIn))
                {
                    workedDays++;
                    totalWorkedHours += workedHours;
                }
            }

            var leaveDays = approvedLeave
                .Where(l => l.EmployeeId == employee.Id)
                .Sum(l => CountOverlapDays(l.StartDate, l.EndDate, periodStart, periodEnd));

            var absentDays = Math.Max(0, expectedWorkDays - workedDays - leaveDays);
            var overtimeHours = PayrollCalculator.CalculateOvertimeHours(totalWorkedHours, workedDays);

            var record = PayrollCalculator.Calculate(
                employee,
                companyId,
                request.Year,
                request.Month,
                periodStart,
                periodEnd,
                expectedWorkDays,
                workedDays,
                absentDays,
                leaveDays,
                (decimal)Math.Round(totalWorkedHours, 2),
                overtimeHours);

            if (existing is not null)
            {
                existing.BaseSalary = record.BaseSalary;
                existing.GrossAmount = record.GrossAmount;
                existing.OvertimeAmount = record.OvertimeAmount;
                existing.Deductions = record.Deductions;
                existing.NetAmount = record.NetAmount;
                existing.WorkedHours = record.WorkedHours;
                existing.WorkedDays = record.WorkedDays;
                existing.ExpectedWorkDays = record.ExpectedWorkDays;
                existing.AbsentDays = record.AbsentDays;
                existing.LeaveDays = record.LeaveDays;
                existing.Status = PayrollStatus.Calculated;
                existing.CalculatedAt = DateTime.UtcNow;
                dbContext.Update(existing);
                results.Add(await MapRecordAsync(existing, cancellationToken));
            }
            else
            {
                dbContext.Add(record);
                results.Add(mapper.Map<PayrollRecordDto>(record) with
                {
                    EmployeeName = employee.FullName
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return results;
    }

    public async Task<PagedResult<PayrollRecordDto>> GetAllAsync(
        PayrollQuery query,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var recordsQuery = dbContext.PayrollRecords
            .AsNoTracking()
            .Include(p => p.Employee)
            .AsQueryable();

        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            var ownEmployee = await dbContext.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == currentUserService.UserId, cancellationToken)
                ?? throw new NotFoundException("Employee profile not found.");

            recordsQuery = recordsQuery.Where(p => p.EmployeeId == ownEmployee.Id);
        }

        if (query.Year.HasValue)
        {
            recordsQuery = recordsQuery.Where(p => p.Year == query.Year.Value);
        }

        if (query.Month.HasValue)
        {
            recordsQuery = recordsQuery.Where(p => p.Month == query.Month.Value);
        }

        if (query.EmployeeId.HasValue)
        {
            recordsQuery = recordsQuery.Where(p => p.EmployeeId == query.EmployeeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = Enum.Parse<PayrollStatus>(query.Status, ignoreCase: true);
            recordsQuery = recordsQuery.Where(p => p.Status == status);
        }

        var totalCount = await recordsQuery.CountAsync(cancellationToken);
        var items = await recordsQuery
            .OrderByDescending(p => p.Year)
            .ThenByDescending(p => p.Month)
            .ThenBy(p => p.Employee.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PayrollRecordDto>
        {
            Items = mapper.Map<List<PayrollRecordDto>>(items),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<PayrollRecordDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var record = await dbContext.PayrollRecords
            .AsNoTracking()
            .Include(p => p.Employee)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException("Payroll record not found.");

        await EnsureCanViewRecordAsync(record, cancellationToken);
        return mapper.Map<PayrollRecordDto>(record);
    }

    public async Task<PayrollRecordDto> ApproveAsync(
        Guid id,
        ApprovePayrollRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureManager();

        var record = await dbContext.PayrollRecords
            .Include(p => p.Employee)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException("Payroll record not found.");

        if (record.Status is PayrollStatus.Approved or PayrollStatus.Paid)
        {
            throw new ConflictException("Payroll record is already approved.");
        }

        record.Status = PayrollStatus.Approved;
        record.ApprovedAt = DateTime.UtcNow;
        record.ApprovedByUserId = currentUserService.UserId;
        record.Notes = request.Notes;

        dbContext.Update(record);
        await dbContext.SaveChangesAsync(cancellationToken);

        return mapper.Map<PayrollRecordDto>(record);
    }

    private async Task<PayrollRecordDto> MapRecordAsync(PayrollRecord record, CancellationToken cancellationToken)
    {
        if (record.Employee is null)
        {
            record = await dbContext.PayrollRecords
                .AsNoTracking()
                .Include(p => p.Employee)
                .FirstAsync(p => p.Id == record.Id, cancellationToken);
        }

        return mapper.Map<PayrollRecordDto>(record);
    }

    private async Task EnsureCanViewRecordAsync(PayrollRecord record, CancellationToken cancellationToken)
    {
        if (RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            return;
        }

        var ownEmployee = await dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == currentUserService.UserId, cancellationToken)
            ?? throw new ForbiddenException();

        if (record.EmployeeId != ownEmployee.Id)
        {
            throw new ForbiddenException("You can only view your own payroll records.");
        }
    }

    private static int CountOverlapDays(DateOnly leaveStart, DateOnly leaveEnd, DateOnly periodStart, DateOnly periodEnd)
    {
        var start = leaveStart > periodStart ? leaveStart : periodStart;
        var end = leaveEnd < periodEnd ? leaveEnd : periodEnd;
        return end < start ? 0 : end.DayNumber - start.DayNumber + 1;
    }

    private Guid EnsureManager()
    {
        var companyId = tenantContext.CompanyId
            ?? throw new ForbiddenException("Company context is required.");

        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            throw new ForbiddenException("Only managers can calculate payroll.");
        }

        return companyId;
    }

    private void EnsureTenant() =>
        _ = tenantContext.CompanyId ?? throw new ForbiddenException("Company context is required.");
}
