using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Auth;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Identity;
using Verifix.Infrastructure.Utilities;

namespace Verifix.Infrastructure.Services;

public class AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IApplicationDbContext dbContext,
    ICurrentUserService currentUserService,
    JwtTokenService jwtTokenService) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var existingUser = await userManager.FindByEmailAsync(request.Email);
        if (existingUser is not null)
        {
            throw new ConflictException("User with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            PhoneNumber = request.Phone
        };

        var identityResult = await userManager.CreateAsync(user, request.Password);
        if (!identityResult.Succeeded)
        {
            throw new AppException(string.Join("; ", identityResult.Errors.Select(e => e.Description)));
        }

        var company = new Company
        {
            Id = Guid.NewGuid(),
            Name = request.CompanyName,
            Slug = SlugHelper.Generate(request.CompanyName),
            Email = request.Email,
            Phone = request.Phone,
            SubscriptionTier = SubscriptionTier.Free,
            IsActive = true
        };

        var membership = new CompanyMember
        {
            Id = Guid.NewGuid(),
            CompanyId = company.Id,
            UserId = user.Id,
            Role = UserRole.Owner,
            IsActive = true
        };

        dbContext.Add(company);
        dbContext.Add(membership);
        await dbContext.SaveChangesAsync(cancellationToken);

        var companies = await GetUserCompaniesAsync(user.Id, cancellationToken);
        var (token, expiresAt) = jwtTokenService.GenerateToken(user, company.Id, UserRole.Owner);

        return new AuthResponse(
            token,
            expiresAt,
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            companies);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email)
            ?? throw new UnauthorizedAppException("Invalid email or password.");

        var signInResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!signInResult.Succeeded)
        {
            throw new UnauthorizedAppException("Invalid email or password.");
        }

        var companies = await GetUserCompaniesAsync(user.Id, cancellationToken);
        var defaultCompany = companies.FirstOrDefault();
        var (token, expiresAt) = defaultCompany is null
            ? jwtTokenService.GenerateToken(user)
            : jwtTokenService.GenerateToken(
                user,
                defaultCompany.CompanyId,
                Enum.Parse<UserRole>(defaultCompany.Role, ignoreCase: true));

        return new AuthResponse(
            token,
            expiresAt,
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            companies);
    }

    public async Task<SwitchCompanyResponse> SwitchCompanyAsync(
        SwitchCompanyRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUserService.UserId
            ?? throw new UnauthorizedAppException();

        var membership = await dbContext.CompanyMembers
            .Include(m => m.Company)
            .FirstOrDefaultAsync(m =>
                m.UserId == userId &&
                m.CompanyId == request.CompanyId &&
                m.IsActive,
                cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this company.");

        var user = await userManager.FindByIdAsync(userId)
            ?? throw new UnauthorizedAppException();

        var (token, expiresAt) = jwtTokenService.GenerateToken(user, membership.CompanyId, membership.Role);

        return new SwitchCompanyResponse(
            token,
            expiresAt,
            membership.CompanyId,
            membership.Company.Name,
            membership.Role.ToString());
    }

    private async Task<IReadOnlyList<CompanyMembershipDto>> GetUserCompaniesAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        return await dbContext.CompanyMembers
            .AsNoTracking()
            .Where(m => m.UserId == userId && m.IsActive)
            .Include(m => m.Company)
            .OrderBy(m => m.Company.Name)
            .Select(m => new CompanyMembershipDto(
                m.CompanyId,
                m.Company.Name,
                m.Role.ToString()))
            .ToListAsync(cancellationToken);
    }
}
