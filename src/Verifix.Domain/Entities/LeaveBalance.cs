using Verifix.Domain.Common;
using Verifix.Domain.Enums;

namespace Verifix.Domain.Entities;

public class LeaveBalance : BaseEntity, ITenantEntity
{
    public Guid CompanyId { get; set; }
    public Guid EmployeeId { get; set; }
    public LeaveType LeaveType { get; set; }
    public int Year { get; set; }
    public decimal AllocatedDays { get; set; }
    public decimal UsedDays { get; set; }
    public decimal PendingDays { get; set; }

    public Company Company { get; set; } = null!;
    public Employee Employee { get; set; } = null!;

    public decimal RemainingDays => AllocatedDays - UsedDays - PendingDays;
}
