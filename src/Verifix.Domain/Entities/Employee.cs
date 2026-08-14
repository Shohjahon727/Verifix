using Verifix.Domain.Common;
using Verifix.Domain.Enums;

namespace Verifix.Domain.Entities;

public class Employee : BaseEntity, ITenantEntity, ISoftDeletable
{
    public Guid CompanyId { get; set; }
    public string? UserId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Position { get; set; }
    public string? Department { get; set; }
    public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;
    public DateTime? HiredAt { get; set; }
    public PayType PayType { get; set; } = PayType.Fixed;
    public decimal BaseSalary { get; set; }
    public decimal? HourlyRate { get; set; }
    public byte[]? FaceEmbedding { get; set; }
    public DateTime? FaceEnrolledAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public Company Company { get; set; } = null!;
    public ICollection<AttendanceLog> AttendanceLogs { get; set; } = [];
    public ICollection<Shift> Shifts { get; set; } = [];
    public ICollection<LeaveRequest> LeaveRequests { get; set; } = [];
    public ICollection<LeaveBalance> LeaveBalances { get; set; } = [];
    public ICollection<PayrollRecord> PayrollRecords { get; set; } = [];
    public ICollection<AiInsight> AiInsights { get; set; } = [];
    public ICollection<ComplianceViolation> ComplianceViolations { get; set; } = [];

    public string FullName => $"{FirstName} {LastName}".Trim();
}
