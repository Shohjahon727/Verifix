namespace Verifix.Application.DTOs.Reports;

public record AttendanceReportQuery(
    DateOnly From,
    DateOnly To,
    Guid? EmployeeId = null,
    int Page = 1,
    int PageSize = 20);

public record AttendanceDailyReportDto(
    Guid EmployeeId,
    string EmployeeName,
    DateOnly Date,
    DateTime? CheckIn,
    DateTime? CheckOut,
    double WorkedHours,
    double BreakHours,
    string Status,
    bool IsWithinGeofence);

public record AttendanceSummaryReportDto(
    Guid? EmployeeId,
    string? EmployeeName,
    DateOnly From,
    DateOnly To,
    int TotalWorkDays,
    int PresentDays,
    int AbsentDays,
    int LeaveDays,
    double TotalWorkedHours,
    double AverageWorkedHours,
    int LateArrivals,
    int EarlyDepartures);

public record DashboardReportDto(
    DateOnly Date,
    int TotalEmployees,
    int PresentToday,
    int AbsentToday,
    int OnLeaveToday,
    int LateToday,
    double AttendanceRate,
    IReadOnlyList<RecentAttendanceDto> RecentCheckIns);

public record RecentAttendanceDto(
    Guid EmployeeId,
    string EmployeeName,
    string Type,
    DateTime Timestamp,
    bool IsWithinGeofence);
