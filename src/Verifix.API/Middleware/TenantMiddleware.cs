using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Verifix.Application.Interfaces;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Persistence;

namespace Verifix.API.Middleware;

public class TenantMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        ITenantContext tenantContext,
        ApplicationDbContext dbContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var companyIdClaim = context.User.FindFirstValue("company_id");
            var roleClaim = context.User.FindFirstValue(ClaimTypes.Role);
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (Guid.TryParse(companyIdClaim, out var companyId) &&
                Enum.TryParse<UserRole>(roleClaim, ignoreCase: true, out var role))
            {
                var hasAccess = await dbContext.CompanyMembersSet
                    .AsNoTracking()
                    .AnyAsync(m =>
                        m.UserId == userId &&
                        m.CompanyId == companyId &&
                        m.IsActive);

                if (hasAccess)
                {
                    tenantContext.SetTenant(companyId, role);
                }
            }
        }

        await next(context);
    }
}
