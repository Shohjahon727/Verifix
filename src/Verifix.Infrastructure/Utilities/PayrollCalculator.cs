using Verifix.Domain.Entities;
using Verifix.Domain.Enums;

namespace Verifix.Infrastructure.Utilities;

public static class PayrollCalculator
{
    private const decimal OvertimeMultiplier = 1.5m;
    private const decimal StandardDailyHours = 8m;

    public static PayrollRecord Calculate(
        Employee employee,
        Guid companyId,
        int year,
        int month,
        DateOnly periodStart,
        DateOnly periodEnd,
        int expectedWorkDays,
        int workedDays,
        int absentDays,
        int leaveDays,
        decimal workedHours,
        decimal overtimeHours)
    {
        var (gross, overtime, deductions, net) = employee.PayType switch
        {
            PayType.Hourly => CalculateHourly(employee, workedHours, overtimeHours, absentDays, expectedWorkDays),
            _ => CalculateFixed(employee, workedDays, expectedWorkDays, leaveDays, overtimeHours)
        };

        return new PayrollRecord
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            EmployeeId = employee.Id,
            Year = year,
            Month = month,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            PayType = employee.PayType,
            BaseSalary = employee.BaseSalary,
            GrossAmount = gross,
            OvertimeAmount = overtime,
            Deductions = deductions,
            NetAmount = net,
            WorkedHours = workedHours,
            WorkedDays = workedDays,
            ExpectedWorkDays = expectedWorkDays,
            AbsentDays = absentDays,
            LeaveDays = leaveDays,
            Status = PayrollStatus.Calculated,
            CalculatedAt = DateTime.UtcNow
        };
    }

    private static (decimal Gross, decimal Overtime, decimal Deductions, decimal Net) CalculateFixed(
        Employee employee,
        int workedDays,
        int expectedWorkDays,
        int leaveDays,
        decimal overtimeHours)
    {
        var baseSalary = employee.BaseSalary;
        var dailyRate = expectedWorkDays > 0 ? baseSalary / expectedWorkDays : 0;
        var paidDays = Math.Max(0, workedDays + leaveDays);
        var gross = Math.Round(dailyRate * paidDays, 2);
        var overtime = Math.Round(overtimeHours * (dailyRate / StandardDailyHours) * OvertimeMultiplier, 2);
        var deductions = Math.Round(Math.Max(0, expectedWorkDays - paidDays) * dailyRate, 2);
        var net = Math.Max(0, gross + overtime - deductions);

        return (gross, overtime, deductions, net);
    }

    private static (decimal Gross, decimal Overtime, decimal Deductions, decimal Net) CalculateHourly(
        Employee employee,
        decimal workedHours,
        decimal overtimeHours,
        int absentDays,
        int expectedWorkDays)
    {
        var hourlyRate = employee.HourlyRate ?? 0;
        var regularHours = Math.Max(0, workedHours - overtimeHours);
        var gross = Math.Round(regularHours * hourlyRate, 2);
        var overtime = Math.Round(overtimeHours * hourlyRate * OvertimeMultiplier, 2);
        var deductions = expectedWorkDays > 0
            ? Math.Round(absentDays * StandardDailyHours * hourlyRate, 2)
            : 0;
        var net = Math.Max(0, gross + overtime - deductions);

        return (gross, overtime, deductions, net);
    }

    public static decimal CalculateOvertimeHours(double workedHours, int workDays)
    {
        if (workDays <= 0)
        {
            return 0;
        }

        var expectedHours = workDays * (double)StandardDailyHours;
        return (decimal)Math.Max(0, Math.Round(workedHours - expectedHours, 2));
    }
}
