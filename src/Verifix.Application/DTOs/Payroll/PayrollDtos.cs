namespace Verifix.Application.DTOs.Payroll;

public record PayrollRecordDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    int Year,
    int Month,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    string PayType,
    decimal BaseSalary,
    decimal GrossAmount,
    decimal OvertimeAmount,
    decimal Deductions,
    decimal NetAmount,
    decimal WorkedHours,
    int WorkedDays,
    int ExpectedWorkDays,
    int AbsentDays,
    int LeaveDays,
    string Status,
    DateTime CalculatedAt,
    DateTime? ApprovedAt);

public record CalculatePayrollRequest(
    int Year,
    int Month,
    Guid? EmployeeId = null,
    bool Recalculate = false);

public record PayrollQuery(
    int? Year = null,
    int? Month = null,
    Guid? EmployeeId = null,
    string? Status = null,
    int Page = 1,
    int PageSize = 20);

public record ApprovePayrollRequest(string? Notes);
