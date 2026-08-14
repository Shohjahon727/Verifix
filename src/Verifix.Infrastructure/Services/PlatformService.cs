using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Platform;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Options;

namespace Verifix.Infrastructure.Services;

public class PlatformService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    ICacheService cacheService,
    IOptions<RateLimitingOptions> rateLimitingOptions,
    IOptions<BackgroundJobOptions> backgroundJobOptions) : IPlatformService
{
    public async Task<PlatformStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        _ = tenantContext.CompanyId ?? throw new ForbiddenException("Company context is required.");

        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            throw new ForbiddenException("Only managers can view platform status.");
        }

        var pendingJobs = await dbContext.BackgroundJobRuns
            .CountAsync(j => j.Status == BackgroundJobStatus.Pending, cancellationToken);

        var runningJobs = await dbContext.BackgroundJobRuns
            .CountAsync(j => j.Status == BackgroundJobStatus.Running, cancellationToken);

        return new PlatformStatusDto(
            "Phase 5",
            rateLimitingOptions.Value.Enabled,
            cacheService.IsDistributed,
            backgroundJobOptions.Value.Enabled,
            pendingJobs,
            runningJobs,
            DateTime.UtcNow);
    }
}
