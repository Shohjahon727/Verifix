using Verifix.Application.DTOs.Attendance;
using Verifix.Application.DTOs.Auth;
using Verifix.Application.DTOs.Companies;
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
using Verifix.Application.DTOs.Platform;
using Verifix.Application.Common;

namespace Verifix.Application.Interfaces.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<SwitchCompanyResponse> SwitchCompanyAsync(SwitchCompanyRequest request, CancellationToken cancellationToken = default);
}

public interface ICompanyService
{
    Task<CompanyDto> GetCurrentCompanyAsync(CancellationToken cancellationToken = default);
    Task<CompanyDto> UpdateCurrentCompanyAsync(UpdateCompanyRequest request, CancellationToken cancellationToken = default);
}

public interface IEmployeeService
{
    Task<PagedResult<EmployeeDto>> GetAllAsync(int page, int pageSize, string? search, CancellationToken cancellationToken = default);
    Task<EmployeeDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeDto> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<EmployeeDto> UpdateAsync(Guid id, UpdateEmployeeRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IWorkZoneService
{
    Task<IReadOnlyList<WorkZoneDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<WorkZoneDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<WorkZoneDto> CreateAsync(CreateWorkZoneRequest request, CancellationToken cancellationToken = default);
    Task<WorkZoneDto> UpdateAsync(Guid id, UpdateWorkZoneRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IAttendanceService
{
    Task<PagedResult<AttendanceLogDto>> GetAllAsync(AttendanceQuery query, CancellationToken cancellationToken = default);
    Task<AttendanceLogDto> CreateAsync(CreateAttendanceRequest request, CancellationToken cancellationToken = default);
}

public interface IShiftService
{
    Task<PagedResult<ShiftDto>> GetAllAsync(ShiftQuery query, CancellationToken cancellationToken = default);
    Task<ShiftDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ShiftDto> CreateAsync(CreateShiftRequest request, CancellationToken cancellationToken = default);
    Task<ShiftDto> UpdateAsync(Guid id, UpdateShiftRequest request, CancellationToken cancellationToken = default);
    Task<ShiftDto> CancelAsync(Guid id, CancelShiftRequest request, CancellationToken cancellationToken = default);
}

public interface ILeaveService
{
    Task<PagedResult<LeaveRequestDto>> GetRequestsAsync(LeaveRequestQuery query, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> GetRequestByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> CreateRequestAsync(CreateLeaveRequest request, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> ApproveAsync(Guid id, ReviewLeaveRequest request, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> RejectAsync(Guid id, ReviewLeaveRequest request, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> CancelAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeaveBalanceDto>> GetBalancesAsync(Guid employeeId, int? year, CancellationToken cancellationToken = default);
    Task<LeaveBalanceDto> UpsertBalanceAsync(UpsertLeaveBalanceRequest request, CancellationToken cancellationToken = default);
}

public interface IReportService
{
    Task<PagedResult<AttendanceDailyReportDto>> GetDailyAttendanceAsync(AttendanceReportQuery query, CancellationToken cancellationToken = default);
    Task<AttendanceSummaryReportDto> GetAttendanceSummaryAsync(AttendanceReportQuery query, CancellationToken cancellationToken = default);
    Task<DashboardReportDto> GetDashboardAsync(DateOnly? date, CancellationToken cancellationToken = default);
}

public interface IPayrollService
{
    Task<IReadOnlyList<PayrollRecordDto>> CalculateAsync(CalculatePayrollRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<PayrollRecordDto>> GetAllAsync(PayrollQuery query, CancellationToken cancellationToken = default);
    Task<PayrollRecordDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PayrollRecordDto> ApproveAsync(Guid id, ApprovePayrollRequest request, CancellationToken cancellationToken = default);
}

public interface IFaceService
{
    Task<FaceEnrollmentStatusDto> EnrollAsync(Guid employeeId, EnrollFaceRequest request, CancellationToken cancellationToken = default);
    Task<FaceVerificationResultDto> VerifyAsync(VerifyFaceRequest request, CancellationToken cancellationToken = default);
    Task<FaceEnrollmentStatusDto> GetStatusAsync(Guid employeeId, CancellationToken cancellationToken = default);
    Task DeleteEnrollmentAsync(Guid employeeId, CancellationToken cancellationToken = default);
}

public interface ITelegramIntegrationService
{
    Task<TelegramSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task<TelegramSettingsDto> UpsertSettingsAsync(UpsertTelegramSettingsRequest request, CancellationToken cancellationToken = default);
    Task<TelegramWebhookResponse> HandleWebhookAsync(string secret, TelegramWebhookUpdate update, CancellationToken cancellationToken = default);
    Task SendTestNotificationAsync(CancellationToken cancellationToken = default);
    Task NotifyAttendanceAsync(Guid employeeId, string type, DateTime timestamp, CancellationToken cancellationToken = default);
}

public interface IAiInsightService
{
    Task<AiScanResultDto> ScanAsync(AiScanRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<AiInsightDto>> GetInsightsAsync(AiInsightQuery query, CancellationToken cancellationToken = default);
    Task<AiInsightDto> GetInsightByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AiInsightDto> AcknowledgeAsync(Guid id, AcknowledgeInsightRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BurnoutRiskDto>> GetBurnoutRisksAsync(BurnoutRiskQuery query, CancellationToken cancellationToken = default);
}

public interface IComplianceService
{
    Task<ComplianceAuditResultDto> RunAuditAsync(ComplianceAuditRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<ComplianceViolationDto>> GetViolationsAsync(ComplianceViolationQuery query, CancellationToken cancellationToken = default);
    Task<ComplianceViolationDto> GetViolationByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ComplianceViolationDto> ResolveAsync(Guid id, ResolveComplianceViolationRequest request, CancellationToken cancellationToken = default);
    Task<ComplianceSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}

public interface IBackgroundJobService
{
    Task<BackgroundJobDto> EnqueueAsync(EnqueueJobRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<BackgroundJobDto>> GetAllAsync(JobQuery query, CancellationToken cancellationToken = default);
    Task<BackgroundJobDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobScheduleDto>> GetSchedulesAsync(CancellationToken cancellationToken = default);
}

public interface IPlatformService
{
    Task<PlatformStatusDto> GetStatusAsync(CancellationToken cancellationToken = default);
}
