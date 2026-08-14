using Verifix.Domain.Entities;
using Verifix.Domain.Enums;

namespace Verifix.Infrastructure.Utilities;

public static class AttendanceReportHelper
{
    public const double StandardWorkHours = 8;
    public static readonly TimeOnly StandardStartTime = new(9, 0);

    public static int CountWorkDays(DateOnly from, DateOnly to)
    {
        var count = 0;
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            if (date.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
            {
                count++;
            }
        }

        return count;
    }

    public static IReadOnlyList<DateOnly> EnumerateDates(DateOnly from, DateOnly to) =>
        Enumerable.Range(0, to.DayNumber - from.DayNumber + 1)
            .Select(offset => from.AddDays(offset))
            .ToList();

    public static double CalculateWorkedHours(IReadOnlyList<AttendanceLog> dayLogs)
    {
        var ordered = dayLogs.OrderBy(l => l.Timestamp).ToList();
        double totalMinutes = 0;
        DateTime? checkIn = null;
        DateTime? breakStart = null;

        foreach (var log in ordered)
        {
            switch (log.Type)
            {
                case AttendanceType.CheckIn when checkIn is null:
                    checkIn = log.Timestamp;
                    break;
                case AttendanceType.BreakStart when checkIn is not null && breakStart is null:
                    totalMinutes += (log.Timestamp - checkIn.Value).TotalMinutes;
                    breakStart = log.Timestamp;
                    checkIn = null;
                    break;
                case AttendanceType.BreakEnd:
                    checkIn = log.Timestamp;
                    breakStart = null;
                    break;
                case AttendanceType.CheckOut when checkIn is not null:
                    totalMinutes += (log.Timestamp - checkIn.Value).TotalMinutes;
                    checkIn = null;
                    break;
            }
        }

        return Math.Round(totalMinutes / 60, 2);
    }

    public static double CalculateBreakHours(IReadOnlyList<AttendanceLog> dayLogs)
    {
        var ordered = dayLogs.OrderBy(l => l.Timestamp).ToList();
        double totalMinutes = 0;
        DateTime? breakStart = null;

        foreach (var log in ordered)
        {
            if (log.Type == AttendanceType.BreakStart)
            {
                breakStart = log.Timestamp;
            }
            else if (log.Type == AttendanceType.BreakEnd && breakStart is not null)
            {
                totalMinutes += (log.Timestamp - breakStart.Value).TotalMinutes;
                breakStart = null;
            }
        }

        return Math.Round(totalMinutes / 60, 2);
    }

    public static string ResolveDayStatus(
        IReadOnlyList<AttendanceLog> dayLogs,
        bool isOnLeave,
        bool isWorkDay)
    {
        if (isOnLeave)
        {
            return "OnLeave";
        }

        if (!isWorkDay)
        {
            return "Weekend";
        }

        if (dayLogs.Count == 0)
        {
            return "Absent";
        }

        var hasCheckIn = dayLogs.Any(l => l.Type == AttendanceType.CheckIn);
        var hasCheckOut = dayLogs.Any(l => l.Type == AttendanceType.CheckOut);

        if (hasCheckIn && hasCheckOut)
        {
            return "Present";
        }

        return hasCheckIn ? "Partial" : "Absent";
    }

    public static bool IsLateArrival(DateTime? checkIn, TimeOnly standardStart = default)
    {
        if (checkIn is null)
        {
            return false;
        }

        var start = standardStart == default ? StandardStartTime : standardStart;
        var arrival = TimeOnly.FromDateTime(checkIn.Value);
        return arrival > start.AddMinutes(15);
    }

    public static bool IsEarlyDeparture(DateTime? checkOut)
    {
        if (checkOut is null)
        {
            return false;
        }

        var departure = TimeOnly.FromDateTime(checkOut.Value);
        return departure < new TimeOnly(17, 45);
    }
}
