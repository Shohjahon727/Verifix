using Verifix.Domain.Enums;

namespace Verifix.Application.Interfaces;

public interface ITenantContext
{
    Guid? CompanyId { get; }
    UserRole? Role { get; }
    bool HasTenant { get; }
    void SetTenant(Guid companyId, UserRole role);
}
