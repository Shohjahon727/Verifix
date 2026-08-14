using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Verifix.Domain.Entities;

namespace Verifix.Infrastructure.Persistence.Configurations;

public class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("companies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(200).IsRequired();
        builder.HasIndex(x => x.Slug).IsUnique();
        builder.Property(x => x.TaxId).HasMaxLength(50);
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.SubscriptionTier).HasConversion<string>().HasMaxLength(50);
    }
}

public class CompanyMemberConfiguration : IEntityTypeConfiguration<CompanyMember>
{
    public void Configure(EntityTypeBuilder<CompanyMember> builder)
    {
        builder.ToTable("company_members");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.CompanyId, x.UserId }).IsUnique();
        builder.Property(x => x.UserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(50);
        builder.HasOne(x => x.Company).WithMany(x => x.Members).HasForeignKey(x => x.CompanyId);
    }
}

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("employees");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.CompanyId, x.EmployeeCode }).IsUnique();
        builder.Property(x => x.EmployeeCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.Property(x => x.Position).HasMaxLength(100);
        builder.Property(x => x.Department).HasMaxLength(100);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.PayType).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.BaseSalary).HasPrecision(18, 2);
        builder.Property(x => x.HourlyRate).HasPrecision(18, 2);
        builder.HasOne(x => x.Company).WithMany(x => x.Employees).HasForeignKey(x => x.CompanyId);
    }
}

public class WorkZoneConfiguration : IEntityTypeConfiguration<WorkZone>
{
    public void Configure(EntityTypeBuilder<WorkZone> builder)
    {
        builder.ToTable("work_zones");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(50);
        builder.HasOne(x => x.Company).WithMany(x => x.WorkZones).HasForeignKey(x => x.CompanyId);
    }
}

public class AttendanceLogConfiguration : IEntityTypeConfiguration<AttendanceLog>
{
    public void Configure(EntityTypeBuilder<AttendanceLog> builder)
    {
        builder.ToTable("attendance_logs");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.CompanyId, x.EmployeeId, x.Timestamp });
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.DeviceId).HasMaxLength(100);
        builder.HasOne(x => x.Company).WithMany(x => x.AttendanceLogs).HasForeignKey(x => x.CompanyId);
        builder.HasOne(x => x.Employee).WithMany(x => x.AttendanceLogs).HasForeignKey(x => x.EmployeeId);
        builder.HasOne(x => x.WorkZone).WithMany(x => x.AttendanceLogs).HasForeignKey(x => x.WorkZoneId);
    }
}

public class ShiftConfiguration : IEntityTypeConfiguration<Shift>
{
    public void Configure(EntityTypeBuilder<Shift> builder)
    {
        builder.ToTable("shifts");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.CompanyId, x.EmployeeId, x.ScheduledStart });
        builder.Property(x => x.Title).HasMaxLength(200);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.CreatedByUserId).HasMaxLength(450);
        builder.HasOne(x => x.Company).WithMany(x => x.Shifts).HasForeignKey(x => x.CompanyId);
        builder.HasOne(x => x.Employee).WithMany(x => x.Shifts).HasForeignKey(x => x.EmployeeId);
        builder.HasOne(x => x.WorkZone).WithMany(x => x.Shifts).HasForeignKey(x => x.WorkZoneId);
    }
}

public class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.ToTable("leave_requests");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.CompanyId, x.EmployeeId, x.Status });
        builder.Property(x => x.LeaveType).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder.Property(x => x.ReviewNotes).HasMaxLength(1000);
        builder.Property(x => x.ReviewedByUserId).HasMaxLength(450);
        builder.HasOne(x => x.Company).WithMany(x => x.LeaveRequests).HasForeignKey(x => x.CompanyId);
        builder.HasOne(x => x.Employee).WithMany(x => x.LeaveRequests).HasForeignKey(x => x.EmployeeId);
    }
}

public class LeaveBalanceConfiguration : IEntityTypeConfiguration<LeaveBalance>
{
    public void Configure(EntityTypeBuilder<LeaveBalance> builder)
    {
        builder.ToTable("leave_balances");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.CompanyId, x.EmployeeId, x.LeaveType, x.Year }).IsUnique();
        builder.Property(x => x.LeaveType).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.AllocatedDays).HasPrecision(5, 1);
        builder.Property(x => x.UsedDays).HasPrecision(5, 1);
        builder.Property(x => x.PendingDays).HasPrecision(5, 1);
        builder.HasOne(x => x.Company).WithMany(x => x.LeaveBalances).HasForeignKey(x => x.CompanyId);
        builder.HasOne(x => x.Employee).WithMany(x => x.LeaveBalances).HasForeignKey(x => x.EmployeeId);
    }
}

public class PayrollRecordConfiguration : IEntityTypeConfiguration<PayrollRecord>
{
    public void Configure(EntityTypeBuilder<PayrollRecord> builder)
    {
        builder.ToTable("payroll_records");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.CompanyId, x.EmployeeId, x.Year, x.Month }).IsUnique();
        builder.Property(x => x.PayType).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.BaseSalary).HasPrecision(18, 2);
        builder.Property(x => x.GrossAmount).HasPrecision(18, 2);
        builder.Property(x => x.OvertimeAmount).HasPrecision(18, 2);
        builder.Property(x => x.Deductions).HasPrecision(18, 2);
        builder.Property(x => x.NetAmount).HasPrecision(18, 2);
        builder.Property(x => x.WorkedHours).HasPrecision(8, 2);
        builder.Property(x => x.ApprovedByUserId).HasMaxLength(450);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.HasOne(x => x.Company).WithMany(x => x.PayrollRecords).HasForeignKey(x => x.CompanyId);
        builder.HasOne(x => x.Employee).WithMany(x => x.PayrollRecords).HasForeignKey(x => x.EmployeeId);
    }
}

public class CompanyTelegramSettingsConfiguration : IEntityTypeConfiguration<CompanyTelegramSettings>
{
    public void Configure(EntityTypeBuilder<CompanyTelegramSettings> builder)
    {
        builder.ToTable("company_telegram_settings");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.CompanyId).IsUnique();
        builder.HasIndex(x => x.WebhookSecret).IsUnique();
        builder.Property(x => x.BotToken).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ChatId).HasMaxLength(50).IsRequired();
        builder.Property(x => x.WebhookSecret).HasMaxLength(64).IsRequired();
        builder.HasOne(x => x.Company).WithOne(x => x.TelegramSettings).HasForeignKey<CompanyTelegramSettings>(x => x.CompanyId);
    }
}

public class AiInsightConfiguration : IEntityTypeConfiguration<AiInsight>
{
    public void Configure(EntityTypeBuilder<AiInsight> builder)
    {
        builder.ToTable("ai_insights");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.CompanyId, x.EmployeeId, x.Category, x.Status });
        builder.Property(x => x.InsightType).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.Category).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.Severity).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Score).HasPrecision(5, 2);
        builder.Property(x => x.AcknowledgedByUserId).HasMaxLength(450);
        builder.Property(x => x.AcknowledgementNotes).HasMaxLength(1000);
        builder.HasOne(x => x.Company).WithMany(x => x.AiInsights).HasForeignKey(x => x.CompanyId);
        builder.HasOne(x => x.Employee).WithMany(x => x.AiInsights).HasForeignKey(x => x.EmployeeId);
    }
}

public class ComplianceViolationConfiguration : IEntityTypeConfiguration<ComplianceViolation>
{
    public void Configure(EntityTypeBuilder<ComplianceViolation> builder)
    {
        builder.ToTable("compliance_violations");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.CompanyId, x.EmployeeId, x.RuleCode, x.Status });
        builder.Property(x => x.RuleCode).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.Severity).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Recommendation).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.RelatedEntityType).HasMaxLength(50);
        builder.Property(x => x.ResolvedByUserId).HasMaxLength(450);
        builder.Property(x => x.ResolutionNotes).HasMaxLength(1000);
        builder.HasOne(x => x.Company).WithMany(x => x.ComplianceViolations).HasForeignKey(x => x.CompanyId);
        builder.HasOne(x => x.Employee).WithMany(x => x.ComplianceViolations).HasForeignKey(x => x.EmployeeId);
    }
}

public class BackgroundJobRunConfiguration : IEntityTypeConfiguration<BackgroundJobRun>
{
    public void Configure(EntityTypeBuilder<BackgroundJobRun> builder)
    {
        builder.ToTable("background_job_runs");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.CompanyId, x.JobType, x.Status, x.CreatedAt });
        builder.Property(x => x.JobType).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(x => x.PayloadJson).HasMaxLength(4000);
        builder.Property(x => x.ResultJson).HasMaxLength(4000);
        builder.Property(x => x.ErrorMessage).HasMaxLength(2000);
        builder.Property(x => x.TriggeredByUserId).HasMaxLength(450);
        builder.HasOne(x => x.Company).WithMany(x => x.BackgroundJobRuns).HasForeignKey(x => x.CompanyId);
    }
}
