using Verifix.Application.Interfaces;
using Verifix.Domain.Enums;

namespace Verifix.Infrastructure.Services;

public class TenantContext : ITenantContext
{
    public Guid? CompanyId { get; private set; }
    public UserRole? Role { get; private set; }
    public bool HasTenant => CompanyId.HasValue;

    public void SetTenant(Guid companyId, UserRole role)
    {
        CompanyId = companyId;
        Role = role;
    }
}
