using Cronos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Verifix.Application.Interfaces;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Options;

namespace Verifix.Infrastructure.BackgroundJobs;

public class BackgroundJobScheduler(
    IServiceScopeFactory scopeFactory,
    IOptions<BackgroundJobOptions> options,
    ILogger<BackgroundJobScheduler> logger) : BackgroundService
{
    private readonly BackgroundJobOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            return;
        }

        logger.LogInformation("Background job scheduler started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ScheduleRecurringJobsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Background job scheduler error.");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    private async Task ScheduleRecurringJobsAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var now = DateTime.UtcNow;

        var companies = await dbContext.Companies
            .AsNoTracking()
            .Where(c => c.IsActive && !c.IsDeleted)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        foreach (var companyId in companies)
        {
            await TryScheduleAsync(dbContext, companyId, BackgroundJobType.PayrollCalculate, _options.PayrollCalculate, now, cancellationToken);
            await TryScheduleAsync(dbContext, companyId, BackgroundJobType.AiScan, _options.AiScan, now, cancellationToken);
            await TryScheduleAsync(dbContext, companyId, BackgroundJobType.ComplianceAudit, _options.ComplianceAudit, now, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task TryScheduleAsync(
        IApplicationDbContext dbContext,
        Guid companyId,
        BackgroundJobType jobType,
        JobScheduleOptions schedule,
        DateTime now,
        CancellationToken cancellationToken)
    {
        if (!schedule.Enabled || string.IsNullOrWhiteSpace(schedule.CronExpression))
        {
            return;
        }

        var cron = CronExpression.Parse(schedule.CronExpression, CronFormat.Standard);
        var windowStart = now.AddMinutes(-5);
        var occurrences = cron.GetOccurrences(windowStart, now, TimeZoneInfo.Utc).ToList();
        if (occurrences.Count == 0)
        {
            return;
        }

        var lastOccurrence = occurrences[^1];

        var alreadyScheduled = await dbContext.BackgroundJobRuns
            .AnyAsync(j =>
                j.CompanyId == companyId &&
                j.JobType == jobType &&
                j.IsRecurring &&
                j.CreatedAt >= lastOccurrence.AddMinutes(-1),
                cancellationToken);

        if (alreadyScheduled)
        {
            return;
        }

        dbContext.Add(new BackgroundJobRun
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            JobType = jobType,
            Status = BackgroundJobStatus.Pending,
            ScheduledAt = now,
            IsRecurring = true,
            CreatedAt = now
        });
    }
}
