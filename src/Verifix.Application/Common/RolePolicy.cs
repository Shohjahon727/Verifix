using Verifix.Domain.Enums;

namespace Verifix.Application.Common;

public static class RolePolicy
{
    public static bool CanManageWorkforce(UserRole? role) =>
        role is UserRole.Owner or UserRole.Admin or UserRole.Manager;

    public static void EnsureCanManageWorkforce(UserRole? role)
    {
        if (!CanManageWorkforce(role))
        {
            throw new Exceptions.ForbiddenException("Manager access or higher is required.");
        }
    }
}
