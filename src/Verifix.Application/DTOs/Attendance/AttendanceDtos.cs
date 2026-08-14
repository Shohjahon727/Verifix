namespace Verifix.Application.DTOs.Attendance;

public record AttendanceLogDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string Type,
    DateTime Timestamp,
    double? Latitude,
    double? Longitude,
    double? AccuracyMeters,
    Guid? WorkZoneId,
    bool IsOfflineSync,
    bool IsWithinGeofence,
    string? Notes);

public record CreateAttendanceRequest(
    Guid EmployeeId,
    string Type,
    DateTime? Timestamp,
    double? Latitude,
    double? Longitude,
    double? AccuracyMeters,
    Guid? WorkZoneId,
    bool IsOfflineSync,
    string? Notes,
    string? DeviceId);

public record AttendanceQuery(
    Guid? EmployeeId,
    DateTime? From,
    DateTime? To,
    int Page = 1,
    int PageSize = 20);
