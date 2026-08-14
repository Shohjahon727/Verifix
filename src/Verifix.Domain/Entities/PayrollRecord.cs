using Verifix.Domain.Common;
using Verifix.Domain.Enums;

namespace Verifix.Domain.Entities;

public class PayrollRecord : BaseEntity, ITenantEntity
{
    public Guid CompanyId { get; set; }
    public Guid EmployeeId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public PayType PayType { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal OvertimeAmount { get; set; }
    public decimal Deductions { get; set; }
    public decimal NetAmount { get; set; }
    public decimal WorkedHours { get; set; }
    public int WorkedDays { get; set; }
    public int ExpectedWorkDays { get; set; }
    public int AbsentDays { get; set; }
    public int LeaveDays { get; set; }
    public PayrollStatus Status { get; set; } = PayrollStatus.Calculated;
    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovedByUserId { get; set; }
    public string? Notes { get; set; }

    public Company Company { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
