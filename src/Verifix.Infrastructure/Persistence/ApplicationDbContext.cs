using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Verifix.Application.Interfaces;
using Verifix.Domain.Common;
using Verifix.Domain.Entities;
using Verifix.Infrastructure.Identity;

namespace Verifix.Infrastructure.Persistence;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    ITenantContext tenantContext)
    : IdentityDbContext<ApplicationUser>(options), IApplicationDbContext
{
    public DbSet<Company> CompaniesSet => Set<Company>();
    public DbSet<CompanyMember> CompanyMembersSet => Set<CompanyMember>();
    public DbSet<Employee> EmployeesSet => Set<Employee>();
    public DbSet<WorkZone> WorkZonesSet => Set<WorkZone>();
    public DbSet<AttendanceLog> AttendanceLogsSet => Set<AttendanceLog>();
    public DbSet<Shift> ShiftsSet => Set<Shift>();
    public DbSet<LeaveRequest> LeaveRequestsSet => Set<LeaveRequest>();
    public DbSet<LeaveBalance> LeaveBalancesSet => Set<LeaveBalance>();
    public DbSet<PayrollRecord> PayrollRecordsSet => Set<PayrollRecord>();
    public DbSet<CompanyTelegramSettings> TelegramSettingsSet => Set<CompanyTelegramSettings>();
    public DbSet<AiInsight> AiInsightsSet => Set<AiInsight>();
    public DbSet<ComplianceViolation> ComplianceViolationsSet => Set<ComplianceViolation>();
    public DbSet<BackgroundJobRun> BackgroundJobRunsSet => Set<BackgroundJobRun>();

    IQueryable<Company> IApplicationDbContext.Companies => CompaniesSet.AsQueryable();
    IQueryable<CompanyMember> IApplicationDbContext.CompanyMembers => CompanyMembersSet.AsQueryable();
    IQueryable<Employee> IApplicationDbContext.Employees => EmployeesSet.AsQueryable();
    IQueryable<WorkZone> IApplicationDbContext.WorkZones => WorkZonesSet.AsQueryable();
    IQueryable<AttendanceLog> IApplicationDbContext.AttendanceLogs => AttendanceLogsSet.AsQueryable();
    IQueryable<Shift> IApplicationDbContext.Shifts => ShiftsSet.AsQueryable();
    IQueryable<LeaveRequest> IApplicationDbContext.LeaveRequests => LeaveRequestsSet.AsQueryable();
    IQueryable<LeaveBalance> IApplicationDbContext.LeaveBalances => LeaveBalancesSet.AsQueryable();
    IQueryable<PayrollRecord> IApplicationDbContext.PayrollRecords => PayrollRecordsSet.AsQueryable();
    IQueryable<CompanyTelegramSettings> IApplicationDbContext.TelegramSettings => TelegramSettingsSet.AsQueryable();
    IQueryable<AiInsight> IApplicationDbContext.AiInsights => AiInsightsSet.AsQueryable();
    IQueryable<ComplianceViolation> IApplicationDbContext.ComplianceViolations => ComplianceViolationsSet.AsQueryable();
    IQueryable<BackgroundJobRun> IApplicationDbContext.BackgroundJobRuns => BackgroundJobRunsSet.AsQueryable();

    void IApplicationDbContext.Add<T>(T entity) => Set<T>().Add(entity);
    void IApplicationDbContext.Update<T>(T entity) => Set<T>().Update(entity);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        ApplyTenantFilters(builder);
    }

    private void ApplyTenantFilters(ModelBuilder builder)
    {
        builder.Entity<Employee>().HasQueryFilter(e =>
            !e.IsDeleted && (!tenantContext.HasTenant || e.CompanyId == tenantContext.CompanyId));

        builder.Entity<WorkZone>().HasQueryFilter(z =>
            !z.IsDeleted && (!tenantContext.HasTenant || z.CompanyId == tenantContext.CompanyId));

        builder.Entity<AttendanceLog>().HasQueryFilter(a =>
            !tenantContext.HasTenant || a.CompanyId == tenantContext.CompanyId);

        builder.Entity<CompanyMember>().HasQueryFilter(m =>
            !tenantContext.HasTenant || m.CompanyId == tenantContext.CompanyId);

        builder.Entity<Shift>().HasQueryFilter(s =>
            !tenantContext.HasTenant || s.CompanyId == tenantContext.CompanyId);

        builder.Entity<LeaveRequest>().HasQueryFilter(l =>
            !tenantContext.HasTenant || l.CompanyId == tenantContext.CompanyId);

        builder.Entity<LeaveBalance>().HasQueryFilter(b =>
            !tenantContext.HasTenant || b.CompanyId == tenantContext.CompanyId);

        builder.Entity<PayrollRecord>().HasQueryFilter(p =>
            !tenantContext.HasTenant || p.CompanyId == tenantContext.CompanyId);

        builder.Entity<CompanyTelegramSettings>().HasQueryFilter(t =>
            !tenantContext.HasTenant || t.CompanyId == tenantContext.CompanyId);

        builder.Entity<AiInsight>().HasQueryFilter(i =>
            !tenantContext.HasTenant || i.CompanyId == tenantContext.CompanyId);

        builder.Entity<ComplianceViolation>().HasQueryFilter(v =>
            !tenantContext.HasTenant || v.CompanyId == tenantContext.CompanyId);

        builder.Entity<BackgroundJobRun>().HasQueryFilter(j =>
            !tenantContext.HasTenant || j.CompanyId == tenantContext.CompanyId);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }

        NormalizeDateTimeKinds();

        return base.SaveChangesAsync(cancellationToken);
    }

    private void NormalizeDateTimeKinds()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            foreach (var property in entry.Properties)
            {
                if (property.CurrentValue is DateTime dateTime && dateTime.Kind == DateTimeKind.Unspecified)
                {
                    property.CurrentValue = DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
                }
            }
        }
    }
}
