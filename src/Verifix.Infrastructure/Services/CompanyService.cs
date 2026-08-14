using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Companies;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;

namespace Verifix.Infrastructure.Services;

public class CompanyService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    IMapper mapper) : ICompanyService
{
    public async Task<CompanyDto> GetCurrentCompanyAsync(CancellationToken cancellationToken = default)
    {
        var companyId = tenantContext.CompanyId
            ?? throw new ForbiddenException("Company context is required.");

        var company = await dbContext.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Company not found.");

        return mapper.Map<CompanyDto>(company);
    }

    public async Task<CompanyDto> UpdateCurrentCompanyAsync(
        UpdateCompanyRequest request,
        CancellationToken cancellationToken = default)
    {
        var companyId = tenantContext.CompanyId
            ?? throw new ForbiddenException("Company context is required.");

        var company = await dbContext.Companies
            .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Company not found.");

        company.Name = request.Name.Trim();
        company.TaxId = request.TaxId;
        company.Address = request.Address;
        company.Phone = request.Phone;
        company.Email = request.Email;

        dbContext.Update(company);
        await dbContext.SaveChangesAsync(cancellationToken);

        return mapper.Map<CompanyDto>(company);
    }
}
