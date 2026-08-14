namespace Verifix.Application.DTOs.Companies;

public record CompanyDto(
    Guid Id,
    string Name,
    string Slug,
    string? TaxId,
    string? Address,
    string? Phone,
    string? Email,
    string SubscriptionTier,
    bool IsActive,
    DateTime CreatedAt);

public record UpdateCompanyRequest(
    string Name,
    string? TaxId,
    string? Address,
    string? Phone,
    string? Email);
