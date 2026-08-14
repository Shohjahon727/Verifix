using System.Text.Json;
using AutoMapper;
using Cronos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Jobs;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Options;

namespace Verifix.Infrastructure.Services;

public class BackgroundJobService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService,
    IOptions<BackgroundJobOptions> options,
    IMapper mapper) : IBackgroundJobService
{
    public async Task<BackgroundJobDto> EnqueueAsync(
        EnqueueJobRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureManager();
        var companyId = tenantContext.CompanyId!.Value;

        if (!Enum.TryParse<BackgroundJobType>(request.JobType, true, out var jobType))
        {
            throw new AppException("Invalid job type.", 400);
        }

        var payload = JsonSerializer.Serialize(new
        {
            request.From,
            request.To,
            request.Year,
            request.Month
        });

        var job = new BackgroundJobRun
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            JobType = jobType,
            Status = BackgroundJobStatus.Pending,
            PayloadJson = payload,
            ScheduledAt = request.ScheduledAt ?? DateTime.UtcNow,
            TriggeredByUserId = currentUserService.UserId,
            IsRecurring = false,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Add(job);
        await dbContext.SaveChangesAsync(cancellationToken);

        return mapper.Map<BackgroundJobDto>(job);
    }

    public async Task<PagedResult<BackgroundJobDto>> GetAllAsync(
        JobQuery query,
        CancellationToken cancellationToken = default)
    {
        EnsureManager();

        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var jobsQuery = dbContext.BackgroundJobRuns.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.JobType) &&
            Enum.TryParse<BackgroundJobType>(query.JobType, true, out var jobType))
        {
            jobsQuery = jobsQuery.Where(j => j.JobType == jobType);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) &&
            Enum.TryParse<BackgroundJobStatus>(query.Status, true, out var status))
        {
            jobsQuery = jobsQuery.Where(j => j.Status == status);
        }

        var totalCount = await jobsQuery.CountAsync(cancellationToken);
        var items = await jobsQuery
            .OrderByDescending(j => j.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<BackgroundJobDto>
        {
            Items = items.Select(j => mapper.Map<BackgroundJobDto>(j)).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<BackgroundJobDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureManager();

        var job = await dbContext.BackgroundJobRuns
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken)
            ?? throw new NotFoundException("Background job not found.");

        return mapper.Map<BackgroundJobDto>(job);
    }

    public Task<IReadOnlyList<JobScheduleDto>> GetSchedulesAsync(CancellationToken cancellationToken = default)
    {
        EnsureManager();

        var now = DateTime.UtcNow;
        var schedules = new List<JobScheduleDto>
        {
            BuildSchedule(BackgroundJobType.PayrollCalculate, options.Value.PayrollCalculate, now),
            BuildSchedule(BackgroundJobType.AiScan, options.Value.AiScan, now),
            BuildSchedule(BackgroundJobType.ComplianceAudit, options.Value.ComplianceAudit, now)
        };

        return Task.FromResult<IReadOnlyList<JobScheduleDto>>(schedules);
    }

    private static JobScheduleDto BuildSchedule(
        BackgroundJobType jobType,
        JobScheduleOptions schedule,
        DateTime now)
    {
        DateTime? nextRun = null;
        if (schedule.Enabled && !string.IsNullOrWhiteSpace(schedule.CronExpression))
        {
            var cron = CronExpression.Parse(schedule.CronExpression, CronFormat.Standard);
            nextRun = cron.GetNextOccurrence(now, TimeZoneInfo.Utc);
        }

        return new JobScheduleDto(
            jobType.ToString(),
            schedule.CronExpression,
            schedule.Enabled,
            null,
            nextRun);
    }

    private void EnsureManager()
    {
        _ = tenantContext.CompanyId ?? throw new ForbiddenException("Company context is required.");
        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            throw new ForbiddenException("Only managers can manage background jobs.");
        }
    }
}
