using Verifix.Domain.Common;
using Verifix.Domain.Enums;

namespace Verifix.Domain.Entities;

public class AttendanceLog : BaseEntity, ITenantEntity
{
    public Guid CompanyId { get; set; }
    public Guid EmployeeId { get; set; }
    public AttendanceType Type { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? AccuracyMeters { get; set; }
    public Guid? WorkZoneId { get; set; }
    public bool IsOfflineSync { get; set; }
    public bool IsWithinGeofence { get; set; }
    public string? FacePhotoUrl { get; set; }
    public string? Notes { get; set; }
    public string? DeviceId { get; set; }

    public Company Company { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
    public WorkZone? WorkZone { get; set; }
}
