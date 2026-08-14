using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Verifix.Application.DTOs.Ai;
using Verifix.Application.DTOs.Compliance;
using Verifix.Application.DTOs.Payroll;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Options;

namespace Verifix.Infrastructure.BackgroundJobs;

public class BackgroundJobProcessor(
    IServiceScopeFactory scopeFactory,
    IOptions<BackgroundJobOptions> options,
    ILogger<BackgroundJobProcessor> logger) : BackgroundService
{
    private readonly BackgroundJobOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("Background job processor is disabled.");
            return;
        }

        logger.LogInformation("Background job processor started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingJobsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Background job processor error.");
            }

            await Task.Delay(TimeSpan.FromSeconds(_options.PollIntervalSeconds), stoppingToken);
        }
    }

    private async Task ProcessPendingJobsAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var executor = scope.ServiceProvider.GetRequiredService<BackgroundJobExecutor>();

        var now = DateTime.UtcNow;
        var pendingJobs = await dbContext.BackgroundJobRuns
            .Where(j => j.Status == BackgroundJobStatus.Pending)
            .Where(j => j.ScheduledAt == null || j.ScheduledAt <= now)
            .OrderBy(j => j.ScheduledAt ?? j.CreatedAt)
            .Take(_options.MaxConcurrentJobs)
            .ToListAsync(cancellationToken);

        foreach (var job in pendingJobs)
        {
            await executor.ExecuteAsync(job, cancellationToken);
        }
    }
}

public class BackgroundJobExecutor(
    IServiceScopeFactory scopeFactory,
    ILogger<BackgroundJobExecutor> logger)
{
    public async Task ExecuteAsync(BackgroundJobRun job, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();

        var tracked = await dbContext.BackgroundJobRuns
            .FirstOrDefaultAsync(j => j.Id == job.Id, cancellationToken);

        if (tracked is null || tracked.Status != BackgroundJobStatus.Pending)
        {
            return;
        }

        tenantContext.SetTenant(tracked.CompanyId, UserRole.Owner);
        tracked.Status = BackgroundJobStatus.Running;
        tracked.StartedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            var result = tracked.JobType switch
            {
                BackgroundJobType.PayrollCalculate => await RunPayrollAsync(scope.ServiceProvider, tracked, cancellationToken),
                BackgroundJobType.AiScan => await RunAiScanAsync(scope.ServiceProvider, tracked, cancellationToken),
                BackgroundJobType.ComplianceAudit => await RunComplianceAuditAsync(scope.ServiceProvider, tracked, cancellationToken),
                _ => throw new InvalidOperationException($"Unsupported job type: {tracked.JobType}")
            };

            tracked.Status = BackgroundJobStatus.Completed;
            tracked.ResultJson = JsonSerializer.Serialize(result);
            tracked.CompletedAt = DateTime.UtcNow;
            tracked.ErrorMessage = null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Background job {JobId} failed.", tracked.Id);
            tracked.Status = BackgroundJobStatus.Failed;
            tracked.ErrorMessage = ex.Message;
            tracked.CompletedAt = DateTime.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task<object> RunPayrollAsync(
        IServiceProvider services,
        BackgroundJobRun job,
        CancellationToken cancellationToken)
    {
        var payrollService = services.GetRequiredService<IPayrollService>();
        var payload = DeserializePayload(job.PayloadJson);
        var now = DateTime.UtcNow;
        var year = payload?.Year ?? (payload?.Month is null ? now.AddMonths(-1).Year : now.Year);
        var month = payload?.Month ?? now.AddMonths(-1).Month;

        var result = await payrollService.CalculateAsync(
            new CalculatePayrollRequest(year, month, null, false),
            cancellationToken);

        return new { year, month, recordsCreated = result.Count };
    }

    private static async Task<object> RunAiScanAsync(
        IServiceProvider services,
        BackgroundJobRun job,
        CancellationToken cancellationToken)
    {
        var aiService = services.GetRequiredService<IAiInsightService>();
        var payload = DeserializePayload(job.PayloadJson);
        var to = payload?.To ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var from = payload?.From ?? to.AddDays(-30);

        var result = await aiService.ScanAsync(
            new AiScanRequest(from, to, null, true),
            cancellationToken);

        return new
        {
            from,
            to,
            result.EmployeesScanned,
            result.AnomaliesDetected,
            result.InsightsPersisted
        };
    }

    private static async Task<object> RunComplianceAuditAsync(
        IServiceProvider services,
        BackgroundJobRun job,
        CancellationToken cancellationToken)
    {
        var complianceService = services.GetRequiredService<IComplianceService>();
        var payload = DeserializePayload(job.PayloadJson);
        var to = payload?.To ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var from = payload?.From ?? to.AddDays(-30);

        var result = await complianceService.RunAuditAsync(
            new ComplianceAuditRequest(from, to, null, true),
            cancellationToken);

        return new
        {
            from,
            to,
            result.EmployeesAudited,
            result.ViolationsFound,
            result.ViolationsPersisted
        };
    }

    private static JobPayload? DeserializePayload(string? payloadJson) =>
        string.IsNullOrWhiteSpace(payloadJson)
            ? null
            : JsonSerializer.Deserialize<JobPayload>(payloadJson);

    private sealed class JobPayload
    {
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
        public int? Year { get; set; }
        public int? Month { get; set; }
    }
}
