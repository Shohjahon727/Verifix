namespace Verifix.Application.DTOs.Leaves;

public record LeaveRequestDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    int TotalDays,
    string? Reason,
    string Status,
    string? ReviewNotes,
    DateTime SubmittedAt,
    DateTime? ReviewedAt);

public record CreateLeaveRequest(
    Guid EmployeeId,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    string? Reason);

public record ReviewLeaveRequest(string? ReviewNotes);

public record LeaveRequestQuery(
    Guid? EmployeeId,
    string? Status,
    string? LeaveType,
    DateOnly? From,
    DateOnly? To,
    int Page = 1,
    int PageSize = 20);

public record LeaveBalanceDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string LeaveType,
    int Year,
    decimal AllocatedDays,
    decimal UsedDays,
    decimal PendingDays,
    decimal RemainingDays);

public record UpsertLeaveBalanceRequest(
    Guid EmployeeId,
    string LeaveType,
    int Year,
    decimal AllocatedDays);
