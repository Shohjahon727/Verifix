namespace Verifix.Application.DTOs.WorkZones;

public record WorkZoneDto(
    Guid Id,
    string Name,
    string? Description,
    string Type,
    double? CenterLatitude,
    double? CenterLongitude,
    double? RadiusMeters,
    string? PolygonCoordinates,
    bool IsActive,
    DateTime CreatedAt);

public record CreateWorkZoneRequest(
    string Name,
    string? Description,
    string Type,
    double? CenterLatitude,
    double? CenterLongitude,
    double? RadiusMeters,
    string? PolygonCoordinates);

public record UpdateWorkZoneRequest(
    string Name,
    string? Description,
    string Type,
    double? CenterLatitude,
    double? CenterLongitude,
    double? RadiusMeters,
    string? PolygonCoordinates,
    bool IsActive);
