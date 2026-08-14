using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Shifts;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Application.Mapping;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;

namespace Verifix.Infrastructure.Services;

public class ShiftService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService,
    IMapper mapper) : IShiftService
{
    public async Task<PagedResult<ShiftDto>> GetAllAsync(
        ShiftQuery query,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var shiftsQuery = dbContext.Shifts
            .AsNoTracking()
            .Include(s => s.Employee)
            .Include(s => s.WorkZone)
            .AsQueryable();

        shiftsQuery = await ApplyEmployeeScopeAsync(shiftsQuery, query.EmployeeId, cancellationToken);

        if (query.From.HasValue)
        {
            shiftsQuery = shiftsQuery.Where(s => s.ScheduledEnd >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            shiftsQuery = shiftsQuery.Where(s => s.ScheduledStart <= query.To.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = MappingProfile.ParseEnum<ShiftStatus>(query.Status);
            shiftsQuery = shiftsQuery.Where(s => s.Status == status);
        }

        var totalCount = await shiftsQuery.CountAsync(cancellationToken);
        var items = await shiftsQuery
            .OrderBy(s => s.ScheduledStart)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ShiftDto>
        {
            Items = mapper.Map<List<ShiftDto>>(items),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ShiftDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var shift = await GetShiftWithIncludesAsync(id, cancellationToken)
            ?? throw new NotFoundException("Shift not found.");

        await EnsureCanAccessEmployeeAsync(shift.EmployeeId, cancellationToken);
        return mapper.Map<ShiftDto>(shift);
    }

    public async Task<ShiftDto> CreateAsync(
        CreateShiftRequest request,
        CancellationToken cancellationToken = default)
    {
        RolePolicy.EnsureCanManageWorkforce(tenantContext.Role);
        var companyId = EnsureTenant();

        await EnsureEmployeeExistsAsync(request.EmployeeId, cancellationToken);
        await EnsureNoOverlapAsync(request.EmployeeId, request.ScheduledStart, request.ScheduledEnd, null, cancellationToken);

        if (request.WorkZoneId.HasValue)
        {
            await EnsureWorkZoneExistsAsync(request.WorkZoneId.Value, cancellationToken);
        }

        var shift = new Shift
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            EmployeeId = request.EmployeeId,
            Title = request.Title?.Trim(),
            ScheduledStart = request.ScheduledStart,
            ScheduledEnd = request.ScheduledEnd,
            BreakDurationMinutes = request.BreakDurationMinutes,
            WorkZoneId = request.WorkZoneId,
            Status = ShiftStatus.Scheduled,
            Notes = request.Notes,
            CreatedByUserId = currentUserService.UserId
        };

        dbContext.Add(shift);
        await dbContext.SaveChangesAsync(cancellationToken);

        shift = await GetShiftWithIncludesAsync(shift.Id, cancellationToken);
        return mapper.Map<ShiftDto>(shift!);
    }

    public async Task<ShiftDto> UpdateAsync(
        Guid id,
        UpdateShiftRequest request,
        CancellationToken cancellationToken = default)
    {
        RolePolicy.EnsureCanManageWorkforce(tenantContext.Role);
        EnsureTenant();

        var shift = await dbContext.Shifts
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException("Shift not found.");

        if (shift.Status == ShiftStatus.Cancelled)
        {
            throw new AppException("Cancelled shifts cannot be updated.");
        }

        await EnsureNoOverlapAsync(
            shift.EmployeeId,
            request.ScheduledStart,
            request.ScheduledEnd,
            shift.Id,
            cancellationToken);

        if (request.WorkZoneId.HasValue)
        {
            await EnsureWorkZoneExistsAsync(request.WorkZoneId.Value, cancellationToken);
        }

        shift.Title = request.Title?.Trim();
        shift.ScheduledStart = request.ScheduledStart;
        shift.ScheduledEnd = request.ScheduledEnd;
        shift.BreakDurationMinutes = request.BreakDurationMinutes;
        shift.WorkZoneId = request.WorkZoneId;
        shift.Status = MappingProfile.ParseEnum<ShiftStatus>(request.Status);
        shift.Notes = request.Notes;

        dbContext.Update(shift);
        await dbContext.SaveChangesAsync(cancellationToken);

        shift = await GetShiftWithIncludesAsync(shift.Id, cancellationToken);
        return mapper.Map<ShiftDto>(shift!);
    }

    public async Task<ShiftDto> CancelAsync(
        Guid id,
        CancelShiftRequest request,
        CancellationToken cancellationToken = default)
    {
        RolePolicy.EnsureCanManageWorkforce(tenantContext.Role);
        EnsureTenant();

        var shift = await dbContext.Shifts
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException("Shift not found.");

        if (shift.Status == ShiftStatus.Cancelled)
        {
            throw new AppException("Shift is already cancelled.");
        }

        shift.Status = ShiftStatus.Cancelled;
        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            shift.Notes = request.Notes.Trim();
        }

        dbContext.Update(shift);
        await dbContext.SaveChangesAsync(cancellationToken);

        shift = await GetShiftWithIncludesAsync(shift.Id, cancellationToken);
        return mapper.Map<ShiftDto>(shift!);
    }

    private async Task<IQueryable<Shift>> ApplyEmployeeScopeAsync(
        IQueryable<Shift> query,
        Guid? employeeId,
        CancellationToken cancellationToken)
    {
        if (employeeId.HasValue)
        {
            await EnsureCanAccessEmployeeAsync(employeeId.Value, cancellationToken);
            return query.Where(s => s.EmployeeId == employeeId.Value);
        }

        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            var ownEmployeeId = await GetCurrentEmployeeIdAsync(cancellationToken)
                ?? throw new ForbiddenException("Employee profile is not linked to your account.");

            return query.Where(s => s.EmployeeId == ownEmployeeId);
        }

        return query;
    }

    private async Task EnsureCanAccessEmployeeAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        if (RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            return;
        }

        var ownEmployeeId = await GetCurrentEmployeeIdAsync(cancellationToken);
        if (ownEmployeeId != employeeId)
        {
            throw new ForbiddenException("You can only access your own records.");
        }
    }

    private async Task<Guid?> GetCurrentEmployeeIdAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(currentUserService.UserId))
        {
            return null;
        }

        return await dbContext.Employees
            .AsNoTracking()
            .Where(e => e.UserId == currentUserService.UserId)
            .Select(e => (Guid?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task EnsureEmployeeExistsAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Employees.AnyAsync(e => e.Id == employeeId, cancellationToken);
        if (!exists)
        {
            throw new NotFoundException("Employee not found.");
        }
    }

    private async Task EnsureWorkZoneExistsAsync(Guid workZoneId, CancellationToken cancellationToken)
    {
        var exists = await dbContext.WorkZones.AnyAsync(z => z.Id == workZoneId, cancellationToken);
        if (!exists)
        {
            throw new NotFoundException("Work zone not found.");
        }
    }

    private async Task EnsureNoOverlapAsync(
        Guid employeeId,
        DateTime start,
        DateTime end,
        Guid? excludeShiftId,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Shifts.Where(s =>
            s.EmployeeId == employeeId &&
            s.Status != ShiftStatus.Cancelled &&
            s.ScheduledStart < end &&
            s.ScheduledEnd > start);

        if (excludeShiftId.HasValue)
        {
            query = query.Where(s => s.Id != excludeShiftId.Value);
        }

        if (await query.AnyAsync(cancellationToken))
        {
            throw new ConflictException("Shift overlaps with an existing schedule.");
        }
    }

    private async Task<Shift?> GetShiftWithIncludesAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.Shifts
            .AsNoTracking()
            .Include(s => s.Employee)
            .Include(s => s.WorkZone)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    private Guid EnsureTenant() =>
        tenantContext.CompanyId ?? throw new ForbiddenException("Company context is required.");
}
