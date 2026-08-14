using Verifix.Domain.Entities;
using Verifix.Domain.Enums;

namespace Verifix.Infrastructure.Utilities;

public static class UzbekistanLaborComplianceChecker
{
    public const double MaxWeeklyHours = 40;
    public const double MaxDailyHours = 12;
    public const double MinRestBetweenShiftsHours = 11;
    public const decimal MinAnnualLeaveDays = 15;

    public record DetectedViolation(
        Guid? EmployeeId,
        ComplianceRuleCode RuleCode,
        ComplianceSeverity Severity,
        string Title,
        string Description,
        string Recommendation,
        string? RelatedEntityType,
        Guid? RelatedEntityId,
        DateOnly? ViolationDate,
        object? Metadata);

    public static IReadOnlyList<DetectedViolation> AuditEmployee(
        Employee employee,
        DateOnly from,
        DateOnly to,
        IReadOnlyList<AttendanceLog> employeeLogs,
        IReadOnlyList<Shift> shifts,
        IReadOnlyList<LeaveBalance> leaveBalances,
        IReadOnlyList<PayrollRecord> payrollRecords)
    {
        var violations = new List<DetectedViolation>();

        CheckWeeklyHours(employee, from, to, employeeLogs, violations);
        CheckDailyHours(employee, from, to, employeeLogs, violations);
        CheckRestBetweenShifts(employee, shifts, violations);
        CheckAnnualLeave(employee, leaveBalances, violations);
        CheckOvertimeInPayroll(employee, from, to, employeeLogs, payrollRecords, violations);
        CheckNightShiftHours(employee, from, to, employeeLogs, violations);

        return violations;
    }

    private static void CheckWeeklyHours(
        Employee employee,
        DateOnly from,
        DateOnly to,
        IReadOnlyList<AttendanceLog> employeeLogs,
        List<DetectedViolation> violations)
    {
        var logsByDate = employeeLogs
            .GroupBy(l => DateOnly.FromDateTime(l.Timestamp))
            .ToDictionary(g => g.Key, g => g.ToList());

        var weekStart = from;
        while (weekStart <= to)
        {
            var weekEnd = weekStart.AddDays(6);
            if (weekEnd > to)
            {
                weekEnd = to;
            }

            var weeklyHours = AttendanceReportHelper.EnumerateDates(weekStart, weekEnd)
                .Sum(date => logsByDate.TryGetValue(date, out var logs)
                    ? AttendanceReportHelper.CalculateWorkedHours(logs)
                    : 0);

            if (weeklyHours > MaxWeeklyHours)
            {
                violations.Add(new DetectedViolation(
                    employee.Id,
                    ComplianceRuleCode.UzWeeklyHoursMax,
                    weeklyHours > MaxWeeklyHours + 8 ? ComplianceSeverity.Critical : ComplianceSeverity.Violation,
                    "Haftalik ish vaqti limiti oshirilgan",
                    $"{employee.FullName}: {weekStart:yyyy-MM-dd} — {weekEnd:yyyy-MM-dd} haftasida {Math.Round(weeklyHours, 1)} soat (limit: {MaxWeeklyHours}).",
                    "Qo'shimcha ish vaqtini qayta rejalashtiring yoki qo'shimcha to'lovni hisoblang.",
                    "Attendance",
                    null,
                    weekEnd,
                    new { weekStart, weekEnd, weeklyHours, limit = MaxWeeklyHours }));
            }

            weekStart = weekStart.AddDays(7);
        }
    }

    private static void CheckDailyHours(
        Employee employee,
        DateOnly from,
        DateOnly to,
        IReadOnlyList<AttendanceLog> employeeLogs,
        List<DetectedViolation> violations)
    {
        var logsByDate = employeeLogs
            .GroupBy(l => DateOnly.FromDateTime(l.Timestamp))
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var date in AttendanceReportHelper.EnumerateDates(from, to))
        {
            if (!logsByDate.TryGetValue(date, out var dayLogs))
            {
                continue;
            }

            var workedHours = AttendanceReportHelper.CalculateWorkedHours(dayLogs);
            if (workedHours > MaxDailyHours)
            {
                violations.Add(new DetectedViolation(
                    employee.Id,
                    ComplianceRuleCode.UzDailyHoursMax,
                    workedHours > MaxDailyHours + 2 ? ComplianceSeverity.Critical : ComplianceSeverity.Violation,
                    "Kunlik ish vaqti limiti oshirilgan",
                    $"{employee.FullName}: {date:yyyy-MM-dd} kuni {Math.Round(workedHours, 1)} soat ishlagan (limit: {MaxDailyHours}).",
                    "Kunlik smena vaqtini qisqartiring yoki qo'shimcha dam olish ta'minlang.",
                    "Attendance",
                    null,
                    date,
                    new { date, workedHours, limit = MaxDailyHours }));
            }
        }
    }

    private static void CheckRestBetweenShifts(
        Employee employee,
        IReadOnlyList<Shift> shifts,
        List<DetectedViolation> violations)
    {
        var ordered = shifts
            .Where(s => s.Status != ShiftStatus.Cancelled)
            .OrderBy(s => s.ScheduledStart)
            .ToList();

        for (var i = 1; i < ordered.Count; i++)
        {
            var previous = ordered[i - 1];
            var current = ordered[i];
            var restHours = (current.ScheduledStart - previous.ScheduledEnd).TotalHours;

            if (restHours < MinRestBetweenShiftsHours)
            {
                violations.Add(new DetectedViolation(
                    employee.Id,
                    ComplianceRuleCode.UzRestBetweenShifts,
                    restHours < 8 ? ComplianceSeverity.Critical : ComplianceSeverity.Violation,
                    "Smenalar orasida yetarli dam olish yo'q",
                    $"{employee.FullName}: smenalar orasida faqat {Math.Round(restHours, 1)} soat dam (minimum: {MinRestBetweenShiftsHours}).",
                    "Keyingi smenani kamida 11 soat keyinroq rejalashtiring.",
                    "Shift",
                    current.Id,
                    DateOnly.FromDateTime(current.ScheduledStart),
                    new
                    {
                        previousShiftId = previous.Id,
                        currentShiftId = current.Id,
                        restHours,
                        minimum = MinRestBetweenShiftsHours
                    }));
            }
        }
    }

    private static void CheckAnnualLeave(
        Employee employee,
        IReadOnlyList<LeaveBalance> leaveBalances,
        List<DetectedViolation> violations)
    {
        if (!employee.HiredAt.HasValue)
        {
            return;
        }

        var tenureMonths = (DateTime.UtcNow - employee.HiredAt.Value).TotalDays / 30;
        if (tenureMonths < 6)
        {
            return;
        }

        var annualBalance = leaveBalances
            .FirstOrDefault(b => b.EmployeeId == employee.Id && b.LeaveType == LeaveType.Annual);

        if (annualBalance is null || annualBalance.AllocatedDays < MinAnnualLeaveDays)
        {
            violations.Add(new DetectedViolation(
                employee.Id,
                ComplianceRuleCode.UzAnnualLeaveMin,
                ComplianceSeverity.Warning,
                "Yillik ta'til normasi ta'minlanmagan",
                $"{employee.FullName}: yillik ta'til ajratilgan kunlar {annualBalance?.AllocatedDays ?? 0} (minimum: {MinAnnualLeaveDays}).",
                "O'zbekiston Mehnat kodeksiga muvofiq kamida 15 kun yillik ta'til ajrating.",
                "LeaveBalance",
                annualBalance?.Id,
                null,
                new { allocatedDays = annualBalance?.AllocatedDays ?? 0, minimum = MinAnnualLeaveDays }));
        }
    }

    private static void CheckOvertimeInPayroll(
        Employee employee,
        DateOnly from,
        DateOnly to,
        IReadOnlyList<AttendanceLog> employeeLogs,
        IReadOnlyList<PayrollRecord> payrollRecords,
        List<DetectedViolation> violations)
    {
        var logsByDate = employeeLogs
            .GroupBy(l => DateOnly.FromDateTime(l.Timestamp))
            .ToDictionary(g => g.Key, g => g.ToList());

        var workDays = AttendanceReportHelper.CountWorkDays(from, to);
        var totalWorkedHours = (decimal)logsByDate.Values.Sum(day => AttendanceReportHelper.CalculateWorkedHours(day));
        var expectedOvertime = PayrollCalculator.CalculateOvertimeHours((double)totalWorkedHours, workDays);

        if (expectedOvertime <= 0)
        {
            return;
        }

        var overlappingPayroll = payrollRecords
            .Where(p => p.EmployeeId == employee.Id)
            .Where(p => p.PeriodStart <= to && p.PeriodEnd >= from)
            .ToList();

        if (overlappingPayroll.Count == 0)
        {
            violations.Add(new DetectedViolation(
                employee.Id,
                ComplianceRuleCode.UzOvertimeUnreflected,
                ComplianceSeverity.Warning,
                "Ortiqcha ish vaqti payroll da aks etmagan",
                $"{employee.FullName}: {Math.Round(expectedOvertime, 1)} soat ortiqcha ish, lekin payroll hisoblanmagan.",
                "Payroll hisoblashni bajaring va qo'shimcha to'lovni tasdiqlang.",
                "Payroll",
                null,
                to,
                new { expectedOvertimeHours = expectedOvertime }));
            return;
        }

        if (overlappingPayroll.All(p => p.OvertimeAmount <= 0))
        {
            violations.Add(new DetectedViolation(
                employee.Id,
                ComplianceRuleCode.UzOvertimeUnreflected,
                ComplianceSeverity.Violation,
                "Ortiqcha ish vaqti to'lovi hisoblanmagan",
                $"{employee.FullName}: {Math.Round(expectedOvertime, 1)} soat ortiqcha ish, payroll da overtime = 0.",
                "Payroll ni qayta hisoblang va overtime to'lovini tekshiring.",
                "Payroll",
                overlappingPayroll[0].Id,
                to,
                new { expectedOvertimeHours = expectedOvertime }));
        }
    }

    private static void CheckNightShiftHours(
        Employee employee,
        DateOnly from,
        DateOnly to,
        IReadOnlyList<AttendanceLog> employeeLogs,
        List<DetectedViolation> violations)
    {
        var nightHours = 0d;
        var logsByDate = employeeLogs
            .GroupBy(l => DateOnly.FromDateTime(l.Timestamp))
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var date in AttendanceReportHelper.EnumerateDates(from, to))
        {
            if (!logsByDate.TryGetValue(date, out var dayLogs))
            {
                continue;
            }

            var checkIn = dayLogs.FirstOrDefault(l => l.Type == AttendanceType.CheckIn)?.Timestamp;
            var checkOut = dayLogs.LastOrDefault(l => l.Type == AttendanceType.CheckOut)?.Timestamp;

            if (checkIn is null || checkOut is null)
            {
                continue;
            }

            nightHours += CalculateNightHours(checkIn.Value, checkOut.Value);
        }

        if (nightHours < 4)
        {
            return;
        }

        violations.Add(new DetectedViolation(
            employee.Id,
            ComplianceRuleCode.UzNightShiftHours,
            ComplianceSeverity.Warning,
            "Tungi smena soatlari aniqlangan",
            $"{employee.FullName}: {from:yyyy-MM-dd} — {to:yyyy-MM-dd} davrida {Math.Round(nightHours, 1)} soat tungi vaqt (22:00-06:00).",
            "Tungi ish uchun +20% ustama to'lovni tekshiring.",
            "Attendance",
            null,
            to,
            new { nightHours, premiumRate = 0.20 }));
    }

    private static double CalculateNightHours(DateTime checkIn, DateTime checkOut)
    {
        var totalNightMinutes = 0d;
        var cursor = checkIn;

        while (cursor < checkOut)
        {
            var nextHour = cursor.AddHours(1);
            if (nextHour > checkOut)
            {
                nextHour = checkOut;
            }

            var hour = cursor.Hour;
            if (hour >= 22 || hour < 6)
            {
                totalNightMinutes += (nextHour - cursor).TotalMinutes;
            }

            cursor = nextHour;
        }

        return Math.Round(totalNightMinutes / 60, 2);
    }
}
