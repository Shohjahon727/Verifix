namespace Verifix.Application.DTOs.Auth;

public record RegisterRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string CompanyName,
    string? Phone);

public record LoginRequest(string Email, string Password);

public record AuthResponse(
    string AccessToken,
    DateTime ExpiresAt,
    string UserId,
    string Email,
    string FullName,
    IReadOnlyList<CompanyMembershipDto> Companies);

public record CompanyMembershipDto(
    Guid CompanyId,
    string CompanyName,
    string Role);

public record SwitchCompanyRequest(Guid CompanyId);

public record SwitchCompanyResponse(
    string AccessToken,
    DateTime ExpiresAt,
    Guid CompanyId,
    string CompanyName,
    string Role);
