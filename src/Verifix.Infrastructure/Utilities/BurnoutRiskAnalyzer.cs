using Verifix.Domain.Entities;
using Verifix.Domain.Enums;

namespace Verifix.Infrastructure.Utilities;

public static class BurnoutRiskAnalyzer
{
    private const double HighWeeklyHoursThreshold = 45;
    private const int MinAnnualLeaveDays = 15;

    public record BurnoutAssessment(
        Guid EmployeeId,
        decimal RiskScore,
        string RiskLevel,
        string Summary,
        IReadOnlyList<string> Factors,
        InsightSeverity Severity);

    public static BurnoutAssessment Analyze(
        Employee employee,
        DateOnly from,
        DateOnly to,
        IReadOnlyList<AttendanceLog> employeeLogs,
        IReadOnlyList<LeaveRequest> approvedLeave,
        IReadOnlyList<LeaveBalance> leaveBalances)
    {
        var factors = new List<string>();
        var score = 0m;

        var logsByDate = employeeLogs
            .GroupBy(l => DateOnly.FromDateTime(l.Timestamp))
            .ToDictionary(g => g.Key, g => g.ToList());

        var workDays = AttendanceReportHelper.CountWorkDays(from, to);
        var totalWorkedHours = logsByDate.Values.Sum(day => AttendanceReportHelper.CalculateWorkedHours(day));
        var overtimeDays = logsByDate.Count(kvp =>
            kvp.Key.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday &&
            AttendanceReportHelper.CalculateWorkedHours(kvp.Value) > AttendanceReportHelper.StandardWorkHours);

        if (workDays > 0)
        {
            var overtimeRatio = (decimal)overtimeDays / workDays;
            if (overtimeRatio >= 0.4m)
            {
                score += 30;
                factors.Add($"Ish kunlarining {Math.Round(overtimeRatio * 100)}% ortiqcha ish vaqti bilan tugagan.");
            }
            else if (overtimeRatio >= 0.25m)
            {
                score += 20;
                factors.Add($"Ish kunlarining {Math.Round(overtimeRatio * 100)}% ortiqcha ish vaqti bilan tugagan.");
            }
        }

        var lateCount = logsByDate
            .Where(kvp => kvp.Key.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
            .Count(kvp =>
            {
                var checkIn = kvp.Value.FirstOrDefault(l => l.Type == AttendanceType.CheckIn)?.Timestamp;
                return AttendanceReportHelper.IsLateArrival(checkIn);
            });

        if (lateCount >= 5)
        {
            score += 20;
            factors.Add($"{lateCount} marta kechikish qayd etilgan.");
        }
        else if (lateCount >= 3)
        {
            score += 10;
            factors.Add($"{lateCount} marta kechikish qayd etilgan.");
        }

        var weeklyHours = CalculateMaxWeeklyHours(from, to, logsByDate);
        if (weeklyHours > HighWeeklyHoursThreshold)
        {
            score += 20;
            factors.Add($"Haftalik maksimal ish vaqti {Math.Round(weeklyHours, 1)} soat (limit: {HighWeeklyHoursThreshold}).");
        }
        else if (weeklyHours > 40)
        {
            score += 10;
            factors.Add($"Haftalik maksimal ish vaqti {Math.Round(weeklyHours, 1)} soat.");
        }

        var leaveDaysInPeriod = approvedLeave
            .Where(l => l.EmployeeId == employee.Id)
            .Where(l => l.StartDate <= to && l.EndDate >= from)
            .Sum(l => CountOverlapDays(l.StartDate, l.EndDate, from, to));

        if (workDays >= 20 && leaveDaysInPeriod == 0)
        {
            score += 15;
            factors.Add("Davrda tasdiqlangan ta'til ishlatilmagan.");
        }

        var annualBalance = leaveBalances
            .FirstOrDefault(b => b.EmployeeId == employee.Id && b.LeaveType == LeaveType.Annual);

        if (annualBalance is not null && annualBalance.RemainingDays < MinAnnualLeaveDays / 2m)
        {
            score += 10;
            factors.Add($"Yillik ta'til qoldig'i past: {annualBalance.RemainingDays} kun.");
        }

        if (employee.HiredAt.HasValue)
        {
            var tenureMonths = (DateTime.UtcNow - employee.HiredAt.Value).TotalDays / 30;
            if (tenureMonths >= 6 && leaveDaysInPeriod == 0 && totalWorkedHours > workDays * 9)
            {
                score += 5;
                factors.Add("Uzoq muddat yuqori ish yuki va ta'tilsiz ishlash.");
            }
        }

        score = Math.Min(100, score);

        var riskLevel = score switch
        {
            >= 81 => "Critical",
            >= 61 => "High",
            >= 31 => "Medium",
            _ => "Low"
        };

        var severity = score switch
        {
            >= 81 => InsightSeverity.Critical,
            >= 61 => InsightSeverity.High,
            >= 31 => InsightSeverity.Medium,
            _ => InsightSeverity.Low
        };

        var summary = factors.Count == 0
            ? "Burnout xavfi past — jiddiy signallar aniqlanmadi."
            : $"Burnout xavfi {riskLevel.ToLower()} ({score}/100).";

        return new BurnoutAssessment(
            employee.Id,
            score,
            riskLevel,
            summary,
            factors,
            severity);
    }

    private static double CalculateMaxWeeklyHours(
        DateOnly from,
        DateOnly to,
        Dictionary<DateOnly, List<AttendanceLog>> logsByDate)
    {
        var maxWeekly = 0d;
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

            maxWeekly = Math.Max(maxWeekly, weeklyHours);
            weekStart = weekStart.AddDays(7);
        }

        return maxWeekly;
    }

    private static int CountOverlapDays(DateOnly leaveStart, DateOnly leaveEnd, DateOnly from, DateOnly to)
    {
        var start = leaveStart > from ? leaveStart : from;
        var end = leaveEnd < to ? leaveEnd : to;
        return end < start ? 0 : end.DayNumber - start.DayNumber + 1;
    }
}
