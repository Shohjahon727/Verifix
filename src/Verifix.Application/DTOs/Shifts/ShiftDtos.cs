namespace Verifix.Application.DTOs.Shifts;

public record ShiftDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string? Title,
    DateTime ScheduledStart,
    DateTime ScheduledEnd,
    int BreakDurationMinutes,
    Guid? WorkZoneId,
    string? WorkZoneName,
    string Status,
    string? Notes,
    DateTime CreatedAt);

public record CreateShiftRequest(
    Guid EmployeeId,
    string? Title,
    DateTime ScheduledStart,
    DateTime ScheduledEnd,
    int BreakDurationMinutes,
    Guid? WorkZoneId,
    string? Notes);

public record UpdateShiftRequest(
    string? Title,
    DateTime ScheduledStart,
    DateTime ScheduledEnd,
    int BreakDurationMinutes,
    Guid? WorkZoneId,
    string Status,
    string? Notes);

public record ShiftQuery(
    Guid? EmployeeId,
    DateTime? From,
    DateTime? To,
    string? Status,
    int Page = 1,
    int PageSize = 20);

public record CancelShiftRequest(string? Notes);
