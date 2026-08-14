using Verifix.Domain.Common;
using Verifix.Domain.Enums;

namespace Verifix.Domain.Entities;

public class Company : BaseEntity, ISoftDeletable
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? TaxId { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public SubscriptionTier SubscriptionTier { get; set; } = SubscriptionTier.Free;
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<CompanyMember> Members { get; set; } = [];
    public ICollection<Employee> Employees { get; set; } = [];
    public ICollection<WorkZone> WorkZones { get; set; } = [];
    public ICollection<AttendanceLog> AttendanceLogs { get; set; } = [];
    public ICollection<Shift> Shifts { get; set; } = [];
    public ICollection<LeaveRequest> LeaveRequests { get; set; } = [];
    public ICollection<LeaveBalance> LeaveBalances { get; set; } = [];
    public ICollection<PayrollRecord> PayrollRecords { get; set; } = [];
    public ICollection<AiInsight> AiInsights { get; set; } = [];
    public ICollection<ComplianceViolation> ComplianceViolations { get; set; } = [];
    public ICollection<BackgroundJobRun> BackgroundJobRuns { get; set; } = [];
    public CompanyTelegramSettings? TelegramSettings { get; set; }
}
