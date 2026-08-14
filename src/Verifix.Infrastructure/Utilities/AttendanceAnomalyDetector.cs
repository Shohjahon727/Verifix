using System.Text.Json;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Utilities;

namespace Verifix.Infrastructure.Utilities;

public static class AttendanceAnomalyDetector
{
    private const int GeofenceViolationThreshold = 2;
    private const int MissingCheckOutThreshold = 3;
    private const double IrregularHoursDeviationHours = 2;

    public record DetectedAnomaly(
        Guid EmployeeId,
        InsightCategory Category,
        InsightSeverity Severity,
        string Title,
        string Description,
        decimal Score,
        object? Metadata);

    public static IReadOnlyList<DetectedAnomaly> Detect(
        Employee employee,
        DateOnly from,
        DateOnly to,
        IReadOnlyList<AttendanceLog> employeeLogs,
        IReadOnlyList<AttendanceLog> allCompanyLogs,
        IReadOnlyList<LeaveRequest> approvedLeave)
    {
        var anomalies = new List<DetectedAnomaly>();
        var logsByDate = employeeLogs
            .GroupBy(l => DateOnly.FromDateTime(l.Timestamp))
            .ToDictionary(g => g.Key, g => g.ToList());

        DetectBuddyPunching(employee, from, to, employeeLogs, allCompanyLogs, anomalies);
        DetectGeofenceViolations(employee, from, to, employeeLogs, anomalies);
        DetectIrregularHours(employee, from, to, logsByDate, anomalies);
        DetectMissingCheckOuts(employee, from, to, logsByDate, anomalies);
        DetectWeekendWork(employee, from, to, logsByDate, approvedLeave, anomalies);
        DetectLateArrivalStreak(employee, from, to, logsByDate, anomalies);
        DetectOvertimeStreak(employee, from, to, logsByDate, anomalies);

        return anomalies;
    }

    private static void DetectBuddyPunching(
        Employee employee,
        DateOnly from,
        DateOnly to,
        IReadOnlyList<AttendanceLog> employeeLogs,
        IReadOnlyList<AttendanceLog> allCompanyLogs,
        List<DetectedAnomaly> anomalies)
    {
        var deviceIds = employeeLogs
            .Where(l => !string.IsNullOrWhiteSpace(l.DeviceId))
            .Select(l => l.DeviceId!)
            .Distinct()
            .ToList();

        foreach (var deviceId in deviceIds)
        {
            var otherEmployees = allCompanyLogs
                .Where(l => l.DeviceId == deviceId && l.EmployeeId != employee.Id)
                .Select(l => l.EmployeeId)
                .Distinct()
                .ToList();

            if (otherEmployees.Count == 0)
            {
                continue;
            }

            anomalies.Add(new DetectedAnomaly(
                employee.Id,
                InsightCategory.BuddyPunching,
                InsightSeverity.Critical,
                "Buddy punching shubhasi",
                $"Xuddi shu qurilma ({deviceId}) {otherEmployees.Count} boshqa xodim tomonidan ham ishlatilgan.",
                95,
                new { deviceId, otherEmployeeIds = otherEmployees }));
        }
    }

    private static void DetectGeofenceViolations(
        Employee employee,
        DateOnly from,
        DateOnly to,
        IReadOnlyList<AttendanceLog> employeeLogs,
        List<DetectedAnomaly> anomalies)
    {
        var violations = employeeLogs
            .Where(l => l.Type == AttendanceType.CheckIn && !l.IsWithinGeofence)
            .ToList();

        if (violations.Count < GeofenceViolationThreshold)
        {
            return;
        }

        anomalies.Add(new DetectedAnomaly(
            employee.Id,
            InsightCategory.GeofenceViolation,
            violations.Count >= 5 ? InsightSeverity.High : InsightSeverity.Medium,
            "Geofence tashqarisida check-in",
            $"{from:yyyy-MM-dd} — {to:yyyy-MM-dd} davrida {violations.Count} marta ish zonasidan tashqarida kelgan.",
            Math.Min(100, 40 + violations.Count * 10),
            new { violationCount = violations.Count }));
    }

    private static void DetectIrregularHours(
        Employee employee,
        DateOnly from,
        DateOnly to,
        Dictionary<DateOnly, List<AttendanceLog>> logsByDate,
        List<DetectedAnomaly> anomalies)
    {
        var checkInHours = logsByDate.Values
            .Select(day => day.FirstOrDefault(l => l.Type == AttendanceType.CheckIn)?.Timestamp)
            .Where(t => t.HasValue)
            .Select(t => t!.Value.TimeOfDay.TotalHours)
            .ToList();

        if (checkInHours.Count < 5)
        {
            return;
        }

        var median = checkInHours.OrderBy(h => h).ElementAt(checkInHours.Count / 2);
        var irregularDays = logsByDate
            .Where(kvp => kvp.Key.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
            .Count(kvp =>
            {
                var checkIn = kvp.Value.FirstOrDefault(l => l.Type == AttendanceType.CheckIn)?.Timestamp;
                return checkIn.HasValue &&
                       Math.Abs(checkIn.Value.TimeOfDay.TotalHours - median) > IrregularHoursDeviationHours;
            });

        if (irregularDays < 3)
        {
            return;
        }

        anomalies.Add(new DetectedAnomaly(
            employee.Id,
            InsightCategory.IrregularHours,
            InsightSeverity.Medium,
            "Noodatiy kelish vaqtlari",
            $"Odatiy vaqtdan ±{IrregularHoursDeviationHours} soatdan ko'p chetlanish: {irregularDays} kun.",
            Math.Min(85, 30 + irregularDays * 8),
            new { irregularDays, medianCheckInHour = Math.Round(median, 2) }));
    }

    private static void DetectMissingCheckOuts(
        Employee employee,
        DateOnly from,
        DateOnly to,
        Dictionary<DateOnly, List<AttendanceLog>> logsByDate,
        List<DetectedAnomaly> anomalies)
    {
        var partialDays = logsByDate
            .Where(kvp => kvp.Key.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
            .Count(kvp =>
            {
                var dayLogs = kvp.Value;
                var hasCheckIn = dayLogs.Any(l => l.Type == AttendanceType.CheckIn);
                var hasCheckOut = dayLogs.Any(l => l.Type == AttendanceType.CheckOut);
                return hasCheckIn && !hasCheckOut;
            });

        if (partialDays < MissingCheckOutThreshold)
        {
            return;
        }

        anomalies.Add(new DetectedAnomaly(
            employee.Id,
            InsightCategory.MissingCheckOut,
            InsightSeverity.Medium,
            "Check-out qilinmagan kunlar",
            $"{partialDays} ta ish kunida check-in bor, lekin check-out yo'q.",
            Math.Min(80, 25 + partialDays * 10),
            new { partialDays }));
    }

    private static void DetectWeekendWork(
        Employee employee,
        DateOnly from,
        DateOnly to,
        Dictionary<DateOnly, List<AttendanceLog>> logsByDate,
        IReadOnlyList<LeaveRequest> approvedLeave,
        List<DetectedAnomaly> anomalies)
    {
        var weekendWorkDays = logsByDate
            .Where(kvp => kvp.Key.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            .Where(kvp => kvp.Value.Any(l => l.Type == AttendanceType.CheckIn))
            .Where(kvp => !approvedLeave.Any(l =>
                l.EmployeeId == employee.Id && kvp.Key >= l.StartDate && kvp.Key <= l.EndDate))
            .Select(kvp => kvp.Key)
            .ToList();

        if (weekendWorkDays.Count == 0)
        {
            return;
        }

        anomalies.Add(new DetectedAnomaly(
            employee.Id,
            InsightCategory.WeekendWork,
            InsightSeverity.Low,
            "Dam olish kunida ishlash",
            $"{weekendWorkDays.Count} ta dam olish kunida davomat qayd etilgan (tasdiqlangan ta'tilsiz).",
            Math.Min(60, 20 + weekendWorkDays.Count * 15),
            new { dates = weekendWorkDays.Select(d => d.ToString("yyyy-MM-dd")).ToList() }));
    }

    private static void DetectLateArrivalStreak(
        Employee employee,
        DateOnly from,
        DateOnly to,
        Dictionary<DateOnly, List<AttendanceLog>> logsByDate,
        List<DetectedAnomaly> anomalies)
    {
        var sortedDates = AttendanceReportHelper.EnumerateDates(from, to)
            .Where(d => d.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
            .OrderBy(d => d)
            .ToList();

        var maxStreak = 0;
        var currentStreak = 0;

        foreach (var date in sortedDates)
        {
            var checkIn = logsByDate.TryGetValue(date, out var dayLogs)
                ? dayLogs.FirstOrDefault(l => l.Type == AttendanceType.CheckIn)?.Timestamp
                : null;

            if (AttendanceReportHelper.IsLateArrival(checkIn))
            {
                currentStreak++;
                maxStreak = Math.Max(maxStreak, currentStreak);
            }
            else
            {
                currentStreak = 0;
            }
        }

        if (maxStreak < 3)
        {
            return;
        }

        anomalies.Add(new DetectedAnomaly(
            employee.Id,
            InsightCategory.LateArrivalStreak,
            maxStreak >= 5 ? InsightSeverity.High : InsightSeverity.Medium,
            "Kechikish ketma-ketligi",
            $"Ketma-ket {maxStreak} kun kechikish qayd etilgan.",
            Math.Min(90, 35 + maxStreak * 10),
            new { streakDays = maxStreak }));
    }

    private static void DetectOvertimeStreak(
        Employee employee,
        DateOnly from,
        DateOnly to,
        Dictionary<DateOnly, List<AttendanceLog>> logsByDate,
        List<DetectedAnomaly> anomalies)
    {
        var sortedDates = AttendanceReportHelper.EnumerateDates(from, to)
            .Where(d => d.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
            .OrderBy(d => d)
            .ToList();

        var maxStreak = 0;
        var currentStreak = 0;

        foreach (var date in sortedDates)
        {
            var workedHours = logsByDate.TryGetValue(date, out var dayLogs)
                ? AttendanceReportHelper.CalculateWorkedHours(dayLogs)
                : 0;

            if (workedHours > AttendanceReportHelper.StandardWorkHours)
            {
                currentStreak++;
                maxStreak = Math.Max(maxStreak, currentStreak);
            }
            else
            {
                currentStreak = 0;
            }
        }

        if (maxStreak < 3)
        {
            return;
        }

        anomalies.Add(new DetectedAnomaly(
            employee.Id,
            InsightCategory.OvertimeStreak,
            maxStreak >= 5 ? InsightSeverity.High : InsightSeverity.Medium,
            "Ortiqcha ish vaqti ketma-ketligi",
            $"Ketma-ket {maxStreak} kun standart {AttendanceReportHelper.StandardWorkHours} soatdan ko'p ishlagan.",
            Math.Min(95, 40 + maxStreak * 10),
            new { streakDays = maxStreak }));
    }

    public static string SerializeMetadata(object? metadata) =>
        metadata is null ? null! : JsonSerializer.Serialize(metadata);
}
