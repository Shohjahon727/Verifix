namespace Verifix.Application.DTOs.Employees;

public record EmployeeDto(
    Guid Id,
    string EmployeeCode,
    string FirstName,
    string LastName,
    string FullName,
    string? Email,
    string? Phone,
    string? Position,
    string? Department,
    string Status,
    string PayType,
    decimal BaseSalary,
    decimal? HourlyRate,
    bool HasFaceEnrolled,
    DateTime? HiredAt,
    DateTime CreatedAt);

public record CreateEmployeeRequest(
    string EmployeeCode,
    string FirstName,
    string LastName,
    string? Email,
    string? Phone,
    string? Position,
    string? Department,
    string PayType = "Fixed",
    decimal BaseSalary = 0,
    decimal? HourlyRate = null,
    DateTime? HiredAt = null);

public record UpdateEmployeeRequest(
    string FirstName,
    string LastName,
    string? Email,
    string? Phone,
    string? Position,
    string? Department,
    string Status,
    string PayType,
    decimal BaseSalary,
    decimal? HourlyRate,
    DateTime? HiredAt);
