using FluentValidation;
using Verifix.Application.DTOs.Attendance;
using Verifix.Application.DTOs.Auth;
using Verifix.Application.DTOs.Employees;
using Verifix.Application.DTOs.Face;
using Verifix.Application.DTOs.Integrations;
using Verifix.Application.DTOs.Leaves;
using Verifix.Application.DTOs.Payroll;
using Verifix.Application.DTOs.Reports;
using Verifix.Application.DTOs.Shifts;
using Verifix.Application.DTOs.WorkZones;
using Verifix.Application.DTOs.Ai;
using Verifix.Application.DTOs.Compliance;
using Verifix.Application.DTOs.Jobs;

namespace Verifix.Application.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(100);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).MaximumLength(20);
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class CreateEmployeeRequestValidator : AbstractValidator<CreateEmployeeRequest>
{
    public CreateEmployeeRequestValidator()
    {
        RuleFor(x => x.EmployeeCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Phone).MaximumLength(20);
        RuleFor(x => x.Position).MaximumLength(100);
        RuleFor(x => x.Department).MaximumLength(100);
        RuleFor(x => x.PayType).NotEmpty().Must(t => t is "Fixed" or "Hourly");
        RuleFor(x => x.BaseSalary).GreaterThanOrEqualTo(0);
        RuleFor(x => x.HourlyRate).GreaterThan(0).When(x => x.PayType == "Hourly");
    }
}

public class UpdateEmployeeRequestValidator : AbstractValidator<UpdateEmployeeRequest>
{
    private static readonly string[] AllowedStatuses = ["Active", "Inactive", "Terminated"];

    public UpdateEmployeeRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Status).NotEmpty().Must(s => AllowedStatuses.Contains(s));
        RuleFor(x => x.PayType).NotEmpty().Must(t => t is "Fixed" or "Hourly");
        RuleFor(x => x.BaseSalary).GreaterThanOrEqualTo(0);
        RuleFor(x => x.HourlyRate).GreaterThan(0).When(x => x.PayType == "Hourly");
    }
}

public class CreateWorkZoneRequestValidator : AbstractValidator<CreateWorkZoneRequest>
{
    public CreateWorkZoneRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Type).NotEmpty().Must(t => t is "Circular" or "Polygon");
        When(x => x.Type == "Circular", () =>
        {
            RuleFor(x => x.CenterLatitude).NotNull().InclusiveBetween(-90, 90);
            RuleFor(x => x.CenterLongitude).NotNull().InclusiveBetween(-180, 180);
            RuleFor(x => x.RadiusMeters).NotNull().GreaterThan(0);
        });
        When(x => x.Type == "Polygon", () =>
        {
            RuleFor(x => x.PolygonCoordinates).NotEmpty();
        });
    }
}

public class CreateAttendanceRequestValidator : AbstractValidator<CreateAttendanceRequest>
{
    public CreateAttendanceRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Type).NotEmpty().Must(t =>
            t is "CheckIn" or "CheckOut" or "BreakStart" or "BreakEnd");
    }
}

public class CreateShiftRequestValidator : AbstractValidator<CreateShiftRequest>
{
    public CreateShiftRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.ScheduledStart).NotEmpty();
        RuleFor(x => x.ScheduledEnd).GreaterThan(x => x.ScheduledStart);
        RuleFor(x => x.BreakDurationMinutes).GreaterThanOrEqualTo(0).LessThanOrEqualTo(480);
        RuleFor(x => x.Title).MaximumLength(200);
    }
}

public class UpdateShiftRequestValidator : AbstractValidator<UpdateShiftRequest>
{
    private static readonly string[] AllowedStatuses =
        ["Scheduled", "InProgress", "Completed", "Cancelled", "Absent"];

    public UpdateShiftRequestValidator()
    {
        RuleFor(x => x.ScheduledStart).NotEmpty();
        RuleFor(x => x.ScheduledEnd).GreaterThan(x => x.ScheduledStart);
        RuleFor(x => x.BreakDurationMinutes).GreaterThanOrEqualTo(0).LessThanOrEqualTo(480);
        RuleFor(x => x.Status).NotEmpty().Must(s => AllowedStatuses.Contains(s));
        RuleFor(x => x.Title).MaximumLength(200);
    }
}

public class CreateLeaveRequestValidator : AbstractValidator<CreateLeaveRequest>
{
    private static readonly string[] AllowedTypes =
        ["Annual", "Sick", "Unpaid", "Maternity", "Other"];

    public CreateLeaveRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.LeaveType).NotEmpty().Must(t => AllowedTypes.Contains(t));
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.Reason).MaximumLength(1000);
    }
}

public class UpsertLeaveBalanceRequestValidator : AbstractValidator<UpsertLeaveBalanceRequest>
{
    private static readonly string[] AllowedTypes = ["Annual", "Sick", "Maternity"];

    public UpsertLeaveBalanceRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.LeaveType).NotEmpty().Must(t => AllowedTypes.Contains(t));
        RuleFor(x => x.Year).InclusiveBetween(2020, 2100);
        RuleFor(x => x.AllocatedDays).GreaterThanOrEqualTo(0).LessThanOrEqualTo(365);
    }
}

public class AttendanceReportQueryValidator : AbstractValidator<AttendanceReportQuery>
{
    public AttendanceReportQueryValidator()
    {
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public class CalculatePayrollRequestValidator : AbstractValidator<CalculatePayrollRequest>
{
    public CalculatePayrollRequestValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2020, 2100);
        RuleFor(x => x.Month).InclusiveBetween(1, 12);
    }
}

public class EnrollFaceRequestValidator : AbstractValidator<EnrollFaceRequest>
{
    public EnrollFaceRequestValidator()
    {
        RuleFor(x => x.Embedding).NotEmpty().Must(e => e.Length is 128 or 256 or 512)
            .WithMessage("Embedding must be 128, 256, or 512 dimensions.");
    }
}

public class VerifyFaceRequestValidator : AbstractValidator<VerifyFaceRequest>
{
    public VerifyFaceRequestValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Embedding).NotEmpty().Must(e => e.Length is 128 or 256 or 512)
            .WithMessage("Embedding must be 128, 256, or 512 dimensions.");
    }
}

public class UpsertTelegramSettingsRequestValidator : AbstractValidator<UpsertTelegramSettingsRequest>
{
    public UpsertTelegramSettingsRequestValidator()
    {
        RuleFor(x => x.BotToken).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ChatId).NotEmpty().MaximumLength(50);
    }
}

public class AiScanRequestValidator : AbstractValidator<AiScanRequest>
{
    public AiScanRequestValidator()
    {
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From);
        RuleFor(x => x.To).Must((request, to) => to.DayNumber - request.From.DayNumber <= 90)
            .WithMessage("Scan period cannot exceed 90 days.");
    }
}

public class AiInsightQueryValidator : AbstractValidator<AiInsightQuery>
{
    public AiInsightQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public class ComplianceAuditRequestValidator : AbstractValidator<ComplianceAuditRequest>
{
    public ComplianceAuditRequestValidator()
    {
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From);
        RuleFor(x => x.To).Must((request, to) => to.DayNumber - request.From.DayNumber <= 90)
            .WithMessage("Audit period cannot exceed 90 days.");
    }
}

public class ComplianceViolationQueryValidator : AbstractValidator<ComplianceViolationQuery>
{
    public ComplianceViolationQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public class EnqueueJobRequestValidator : AbstractValidator<EnqueueJobRequest>
{
    private static readonly string[] AllowedJobTypes =
        ["PayrollCalculate", "AiScan", "ComplianceAudit"];

    public EnqueueJobRequestValidator()
    {
        RuleFor(x => x.JobType).NotEmpty().Must(t => AllowedJobTypes.Contains(t));
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From!.Value)
            .When(x => x.From.HasValue && x.To.HasValue);
        RuleFor(x => x.Year).InclusiveBetween(2020, 2100).When(x => x.Year.HasValue);
        RuleFor(x => x.Month).InclusiveBetween(1, 12).When(x => x.Month.HasValue);
    }
}

public class JobQueryValidator : AbstractValidator<JobQuery>
{
    public JobQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
