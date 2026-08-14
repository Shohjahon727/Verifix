using AutoMapper;
using Verifix.Application.DTOs.Attendance;
using Verifix.Application.DTOs.Companies;
using Verifix.Application.DTOs.Employees;
using Verifix.Application.DTOs.Leaves;
using Verifix.Application.DTOs.Payroll;
using Verifix.Application.DTOs.Shifts;
using Verifix.Application.DTOs.WorkZones;
using Verifix.Application.DTOs.Ai;
using Verifix.Application.DTOs.Compliance;
using Verifix.Application.DTOs.Jobs;
using Verifix.Domain.Entities;

namespace Verifix.Application.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Company, CompanyDto>()
            .ConvertUsing(c => new CompanyDto(
                c.Id,
                c.Name,
                c.Slug,
                c.TaxId,
                c.Address,
                c.Phone,
                c.Email,
                c.SubscriptionTier.ToString(),
                c.IsActive,
                c.CreatedAt));

        CreateMap<Employee, EmployeeDto>()
            .ConvertUsing(e => new EmployeeDto(
                e.Id,
                e.EmployeeCode,
                e.FirstName,
                e.LastName,
                e.FullName,
                e.Email,
                e.Phone,
                e.Position,
                e.Department,
                e.Status.ToString(),
                e.PayType.ToString(),
                e.BaseSalary,
                e.HourlyRate,
                e.FaceEmbedding != null,
                e.HiredAt,
                e.CreatedAt));

        CreateMap<PayrollRecord, PayrollRecordDto>()
            .ConvertUsing(p => new PayrollRecordDto(
                p.Id,
                p.EmployeeId,
                p.Employee != null ? p.Employee.FullName : string.Empty,
                p.Year,
                p.Month,
                p.PeriodStart,
                p.PeriodEnd,
                p.PayType.ToString(),
                p.BaseSalary,
                p.GrossAmount,
                p.OvertimeAmount,
                p.Deductions,
                p.NetAmount,
                p.WorkedHours,
                p.WorkedDays,
                p.ExpectedWorkDays,
                p.AbsentDays,
                p.LeaveDays,
                p.Status.ToString(),
                p.CalculatedAt,
                p.ApprovedAt));

        CreateMap<WorkZone, WorkZoneDto>()
            .ConvertUsing(z => new WorkZoneDto(
                z.Id,
                z.Name,
                z.Description,
                z.Type.ToString(),
                z.CenterLatitude,
                z.CenterLongitude,
                z.RadiusMeters,
                z.PolygonCoordinates,
                z.IsActive,
                z.CreatedAt));

        CreateMap<AttendanceLog, AttendanceLogDto>()
            .ConvertUsing(a => new AttendanceLogDto(
                a.Id,
                a.EmployeeId,
                a.Employee != null ? a.Employee.FullName : string.Empty,
                a.Type.ToString(),
                a.Timestamp,
                a.Latitude,
                a.Longitude,
                a.AccuracyMeters,
                a.WorkZoneId,
                a.IsOfflineSync,
                a.IsWithinGeofence,
                a.Notes));

        CreateMap<Shift, ShiftDto>()
            .ConvertUsing(s => new ShiftDto(
                s.Id,
                s.EmployeeId,
                s.Employee != null ? s.Employee.FullName : string.Empty,
                s.Title,
                s.ScheduledStart,
                s.ScheduledEnd,
                s.BreakDurationMinutes,
                s.WorkZoneId,
                s.WorkZone != null ? s.WorkZone.Name : null,
                s.Status.ToString(),
                s.Notes,
                s.CreatedAt));

        CreateMap<LeaveRequest, LeaveRequestDto>()
            .ConvertUsing(l => new LeaveRequestDto(
                l.Id,
                l.EmployeeId,
                l.Employee != null ? l.Employee.FullName : string.Empty,
                l.LeaveType.ToString(),
                l.StartDate,
                l.EndDate,
                l.TotalDays,
                l.Reason,
                l.Status.ToString(),
                l.ReviewNotes,
                l.SubmittedAt,
                l.ReviewedAt));

        CreateMap<LeaveBalance, LeaveBalanceDto>()
            .ConvertUsing(b => new LeaveBalanceDto(
                b.Id,
                b.EmployeeId,
                b.Employee != null ? b.Employee.FullName : string.Empty,
                b.LeaveType.ToString(),
                b.Year,
                b.AllocatedDays,
                b.UsedDays,
                b.PendingDays,
                b.RemainingDays));

        CreateMap<AiInsight, AiInsightDto>()
            .ConvertUsing(i => new AiInsightDto(
                i.Id,
                i.EmployeeId,
                i.Employee != null ? i.Employee.FullName : string.Empty,
                i.InsightType.ToString(),
                i.Category.ToString(),
                i.Severity.ToString(),
                i.Status.ToString(),
                i.Title,
                i.Description,
                i.Score,
                i.MetadataJson,
                i.PeriodStart,
                i.PeriodEnd,
                i.DetectedAt,
                i.AcknowledgedAt));

        CreateMap<ComplianceViolation, ComplianceViolationDto>()
            .ConvertUsing(v => new ComplianceViolationDto(
                v.Id,
                v.EmployeeId,
                v.Employee != null ? v.Employee.FullName : null,
                v.RuleCode.ToString(),
                v.Severity.ToString(),
                v.Status.ToString(),
                v.Title,
                v.Description,
                v.Recommendation,
                v.RelatedEntityType,
                v.RelatedEntityId,
                v.ViolationDate,
                v.PeriodStart,
                v.PeriodEnd,
                v.DetectedAt,
                v.ResolvedAt));

        CreateMap<BackgroundJobRun, BackgroundJobDto>()
            .ConvertUsing(j => new BackgroundJobDto(
                j.Id,
                j.JobType.ToString(),
                j.Status.ToString(),
                j.PayloadJson,
                j.ResultJson,
                j.ErrorMessage,
                j.ScheduledAt,
                j.StartedAt,
                j.CompletedAt,
                j.IsRecurring,
                j.CreatedAt));
    }

    public static TEnum ParseEnum<TEnum>(string value) where TEnum : struct, Enum =>
        Enum.Parse<TEnum>(value, ignoreCase: true);
}
