using Verifix.Domain.Entities;

namespace Verifix.Application.Interfaces;

public interface IApplicationDbContext
{
    IQueryable<Company> Companies { get; }
    IQueryable<CompanyMember> CompanyMembers { get; }
    IQueryable<Employee> Employees { get; }
    IQueryable<WorkZone> WorkZones { get; }
    IQueryable<AttendanceLog> AttendanceLogs { get; }
    IQueryable<Shift> Shifts { get; }
    IQueryable<LeaveRequest> LeaveRequests { get; }
    IQueryable<LeaveBalance> LeaveBalances { get; }
    IQueryable<PayrollRecord> PayrollRecords { get; }
    IQueryable<CompanyTelegramSettings> TelegramSettings { get; }
    IQueryable<AiInsight> AiInsights { get; }
    IQueryable<ComplianceViolation> ComplianceViolations { get; }
    IQueryable<BackgroundJobRun> BackgroundJobRuns { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    void Add<T>(T entity) where T : class;
    void Update<T>(T entity) where T : class;
}
