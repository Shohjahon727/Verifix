using Verifix.Domain.Common;
using Verifix.Domain.Enums;

namespace Verifix.Domain.Entities;

public class Shift : BaseEntity, ITenantEntity
{
    public Guid CompanyId { get; set; }
    public Guid EmployeeId { get; set; }
    public string? Title { get; set; }
    public DateTime ScheduledStart { get; set; }
    public DateTime ScheduledEnd { get; set; }
    public int BreakDurationMinutes { get; set; }
    public Guid? WorkZoneId { get; set; }
    public ShiftStatus Status { get; set; } = ShiftStatus.Scheduled;
    public string? Notes { get; set; }
    public string? CreatedByUserId { get; set; }

    public Company Company { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
    public WorkZone? WorkZone { get; set; }
}
