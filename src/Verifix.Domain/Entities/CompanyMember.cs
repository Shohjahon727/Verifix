using Verifix.Domain.Common;
using Verifix.Domain.Enums;

namespace Verifix.Domain.Entities;

public class CompanyMember : BaseEntity
{
    public Guid CompanyId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Employee;
    public bool IsActive { get; set; } = true;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    public Company Company { get; set; } = null!;
}
