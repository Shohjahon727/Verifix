using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.WorkZones;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Application.Mapping;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;

namespace Verifix.Infrastructure.Services;

public class WorkZoneService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    IMapper mapper) : IWorkZoneService
{
    public async Task<IReadOnlyList<WorkZoneDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var zones = await dbContext.WorkZones
            .AsNoTracking()
            .OrderBy(z => z.Name)
            .ToListAsync(cancellationToken);

        return mapper.Map<List<WorkZoneDto>>(zones);
    }

    public async Task<WorkZoneDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var zone = await dbContext.WorkZones
            .AsNoTracking()
            .FirstOrDefaultAsync(z => z.Id == id, cancellationToken)
            ?? throw new NotFoundException("Work zone not found.");

        return mapper.Map<WorkZoneDto>(zone);
    }

    public async Task<WorkZoneDto> CreateAsync(
        CreateWorkZoneRequest request,
        CancellationToken cancellationToken = default)
    {
        var companyId = EnsureTenant();
        var zoneType = MappingProfile.ParseEnum<WorkZoneType>(request.Type);

        var zone = new WorkZone
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Name = request.Name.Trim(),
            Description = request.Description,
            Type = zoneType,
            CenterLatitude = request.CenterLatitude,
            CenterLongitude = request.CenterLongitude,
            RadiusMeters = request.RadiusMeters,
            PolygonCoordinates = request.PolygonCoordinates,
            IsActive = true
        };

        dbContext.Add(zone);
        await dbContext.SaveChangesAsync(cancellationToken);

        return mapper.Map<WorkZoneDto>(zone);
    }

    public async Task<WorkZoneDto> UpdateAsync(
        Guid id,
        UpdateWorkZoneRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var zone = await dbContext.WorkZones
            .FirstOrDefaultAsync(z => z.Id == id, cancellationToken)
            ?? throw new NotFoundException("Work zone not found.");

        zone.Name = request.Name.Trim();
        zone.Description = request.Description;
        zone.Type = MappingProfile.ParseEnum<WorkZoneType>(request.Type);
        zone.CenterLatitude = request.CenterLatitude;
        zone.CenterLongitude = request.CenterLongitude;
        zone.RadiusMeters = request.RadiusMeters;
        zone.PolygonCoordinates = request.PolygonCoordinates;
        zone.IsActive = request.IsActive;

        dbContext.Update(zone);
        await dbContext.SaveChangesAsync(cancellationToken);

        return mapper.Map<WorkZoneDto>(zone);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var zone = await dbContext.WorkZones
            .FirstOrDefaultAsync(z => z.Id == id, cancellationToken)
            ?? throw new NotFoundException("Work zone not found.");

        zone.IsDeleted = true;
        zone.DeletedAt = DateTime.UtcNow;
        zone.IsActive = false;

        dbContext.Update(zone);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private Guid EnsureTenant()
    {
        return tenantContext.CompanyId
            ?? throw new ForbiddenException("Company context is required.");
    }
}
