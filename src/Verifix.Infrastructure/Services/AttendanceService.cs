using Microsoft.EntityFrameworkCore;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Attendance;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Application.Mapping;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Persistence;
using Verifix.Infrastructure.Utilities;

namespace Verifix.Infrastructure.Services;

public class AttendanceService(
    ApplicationDbContext dbContext,
    ITenantContext tenantContext,
    ITelegramIntegrationService telegramIntegrationService) : IAttendanceService
{
    public async Task<PagedResult<AttendanceLogDto>> GetAllAsync(
        AttendanceQuery query,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var attendanceQuery = dbContext.AttendanceLogsSet.AsNoTracking().AsQueryable();

        if (query.EmployeeId.HasValue)
        {
            attendanceQuery = attendanceQuery.Where(a => a.EmployeeId == query.EmployeeId.Value);
        }

        if (query.From.HasValue)
        {
            attendanceQuery = attendanceQuery.Where(a => a.Timestamp >= ToUtc(query.From.Value));
        }

        if (query.To.HasValue)
        {
            attendanceQuery = attendanceQuery.Where(a => a.Timestamp <= ToUtc(query.To.Value));
        }

        var totalCount = await attendanceQuery.CountAsync(cancellationToken);
        var logs = await attendanceQuery
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var employeeIds = logs.Select(l => l.EmployeeId).Distinct().ToList();
        var employees = await dbContext.EmployeesSet
            .AsNoTracking()
            .Where(e => employeeIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, cancellationToken);

        return new PagedResult<AttendanceLogDto>
        {
            Items = logs.Select(l => MapToDto(l, employees.GetValueOrDefault(l.EmployeeId))).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<AttendanceLogDto> CreateAsync(
        CreateAttendanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var companyId = EnsureTenant();

        var employee = await dbContext.EmployeesSet
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken)
            ?? throw new NotFoundException("Employee not found.");

        var isWithinGeofence = false;

        if (request.WorkZoneId.HasValue)
        {
            var workZone = await dbContext.WorkZonesSet
                .AsNoTracking()
                .FirstOrDefaultAsync(z => z.Id == request.WorkZoneId.Value, cancellationToken)
                ?? throw new NotFoundException("Work zone not found.");

            if (request.Latitude.HasValue && request.Longitude.HasValue &&
                workZone.Type == WorkZoneType.Circular &&
                workZone.CenterLatitude.HasValue &&
                workZone.CenterLongitude.HasValue &&
                workZone.RadiusMeters.HasValue)
            {
                isWithinGeofence = GeofenceHelper.IsWithinCircularZone(
                    request.Latitude.Value,
                    request.Longitude.Value,
                    workZone.CenterLatitude.Value,
                    workZone.CenterLongitude.Value,
                    workZone.RadiusMeters.Value);
            }
        }

        var log = new AttendanceLog
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            EmployeeId = employee.Id,
            Type = MappingProfile.ParseEnum<AttendanceType>(request.Type),
            Timestamp = ToUtc(request.Timestamp ?? DateTime.UtcNow),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            AccuracyMeters = request.AccuracyMeters,
            WorkZoneId = request.WorkZoneId,
            IsOfflineSync = request.IsOfflineSync,
            IsWithinGeofence = isWithinGeofence,
            Notes = request.Notes,
            DeviceId = request.DeviceId
        };

        dbContext.AttendanceLogsSet.Add(log);
        await dbContext.SaveChangesAsync(cancellationToken);

        if (log.Type is AttendanceType.CheckIn or AttendanceType.CheckOut)
        {
            await telegramIntegrationService.NotifyAttendanceAsync(
                employee.Id,
                log.Type.ToString(),
                log.Timestamp,
                cancellationToken);
        }

        return MapToDto(log, employee);
    }

    private static AttendanceLogDto MapToDto(AttendanceLog log, Employee? employee) =>
        new(
            log.Id,
            log.EmployeeId,
            employee?.FullName ?? string.Empty,
            log.Type.ToString(),
            log.Timestamp,
            log.Latitude,
            log.Longitude,
            log.AccuracyMeters,
            log.WorkZoneId,
            log.IsOfflineSync,
            log.IsWithinGeofence,
            log.Notes);

    private static DateTime ToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

    private Guid EnsureTenant() =>
        tenantContext.CompanyId ?? throw new ForbiddenException("Company context is required.");
}
