using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Employees;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Application.Mapping;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;

namespace Verifix.Infrastructure.Services;

public class EmployeeService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    IMapper mapper) : IEmployeeService
{
    public async Task<PagedResult<EmployeeDto>> GetAllAsync(
        int page,
        int pageSize,
        string? search,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = dbContext.Employees.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(e =>
                e.FirstName.ToLower().Contains(term) ||
                e.LastName.ToLower().Contains(term) ||
                e.EmployeeCode.ToLower().Contains(term) ||
                (e.Email != null && e.Email.ToLower().Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(e => e.FirstName)
            .ThenBy(e => e.LastName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<EmployeeDto>
        {
            Items = mapper.Map<List<EmployeeDto>>(items),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<EmployeeDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var employee = await dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException("Employee not found.");

        return mapper.Map<EmployeeDto>(employee);
    }

    public async Task<EmployeeDto> CreateAsync(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        var companyId = EnsureTenant();

        var codeExists = await dbContext.Employees
            .AnyAsync(e => e.CompanyId == companyId && e.EmployeeCode == request.EmployeeCode, cancellationToken);

        if (codeExists)
        {
            throw new ConflictException("Employee code already exists in this company.");
        }

        var employee = new Employee
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            EmployeeCode = request.EmployeeCode.Trim(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email,
            Phone = request.Phone,
            Position = request.Position,
            Department = request.Department,
            PayType = MappingProfile.ParseEnum<PayType>(request.PayType),
            BaseSalary = request.BaseSalary,
            HourlyRate = request.HourlyRate,
            HiredAt = request.HiredAt,
            Status = EmployeeStatus.Active
        };

        dbContext.Add(employee);
        await dbContext.SaveChangesAsync(cancellationToken);

        return mapper.Map<EmployeeDto>(employee);
    }

    public async Task<EmployeeDto> UpdateAsync(
        Guid id,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var employee = await dbContext.Employees
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException("Employee not found.");

        employee.FirstName = request.FirstName.Trim();
        employee.LastName = request.LastName.Trim();
        employee.Email = request.Email;
        employee.Phone = request.Phone;
        employee.Position = request.Position;
        employee.Department = request.Department;
        employee.Status = MappingProfile.ParseEnum<EmployeeStatus>(request.Status);
        employee.PayType = MappingProfile.ParseEnum<PayType>(request.PayType);
        employee.BaseSalary = request.BaseSalary;
        employee.HourlyRate = request.HourlyRate;
        employee.HiredAt = request.HiredAt;

        dbContext.Update(employee);
        await dbContext.SaveChangesAsync(cancellationToken);

        return mapper.Map<EmployeeDto>(employee);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var employee = await dbContext.Employees
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException("Employee not found.");

        employee.IsDeleted = true;
        employee.DeletedAt = DateTime.UtcNow;
        employee.Status = EmployeeStatus.Terminated;

        dbContext.Update(employee);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private Guid EnsureTenant()
    {
        return tenantContext.CompanyId
            ?? throw new ForbiddenException("Company context is required.");
    }
}
