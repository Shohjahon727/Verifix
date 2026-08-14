using Microsoft.EntityFrameworkCore;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Face;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Infrastructure.Utilities;

namespace Verifix.Infrastructure.Services;

public class FaceService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService) : IFaceService
{
    public async Task<FaceEnrollmentStatusDto> EnrollAsync(
        Guid employeeId,
        EnrollFaceRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureManager();

        var employee = await dbContext.Employees
            .FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken)
            ?? throw new NotFoundException("Employee not found.");

        employee.FaceEmbedding = FaceEmbeddingHelper.ToBytes(request.Embedding);
        employee.FaceEnrolledAt = DateTime.UtcNow;

        dbContext.Update(employee);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new FaceEnrollmentStatusDto(
            employee.Id,
            employee.FullName,
            true,
            employee.FaceEnrolledAt);
    }

    public async Task<FaceVerificationResultDto> VerifyAsync(
        VerifyFaceRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var employee = await dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken)
            ?? throw new NotFoundException("Employee not found.");

        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            var ownEmployee = await dbContext.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == currentUserService.UserId, cancellationToken);

            if (ownEmployee is null || ownEmployee.Id != request.EmployeeId)
            {
                throw new ForbiddenException("You can only verify your own face.");
            }
        }

        if (employee.FaceEmbedding is null)
        {
            throw new AppException("Face is not enrolled for this employee.", 400);
        }

        var stored = FaceEmbeddingHelper.FromBytes(employee.FaceEmbedding);
        var similarity = FaceEmbeddingHelper.CosineSimilarity(stored, request.Embedding);
        var threshold = FaceEmbeddingHelper.DefaultThreshold;

        return new FaceVerificationResultDto(
            similarity >= threshold,
            Math.Round(similarity, 4),
            threshold,
            employee.FullName);
    }

    public async Task<FaceEnrollmentStatusDto> GetStatusAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var employee = await dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken)
            ?? throw new NotFoundException("Employee not found.");

        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            var ownEmployee = await dbContext.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == currentUserService.UserId, cancellationToken);

            if (ownEmployee is null || ownEmployee.Id != employeeId)
            {
                throw new ForbiddenException("You can only view your own face enrollment status.");
            }
        }

        return new FaceEnrollmentStatusDto(
            employee.Id,
            employee.FullName,
            employee.FaceEmbedding is not null,
            employee.FaceEnrolledAt);
    }

    public async Task DeleteEnrollmentAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        EnsureManager();

        var employee = await dbContext.Employees
            .FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken)
            ?? throw new NotFoundException("Employee not found.");

        employee.FaceEmbedding = null;
        employee.FaceEnrolledAt = null;

        dbContext.Update(employee);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private void EnsureManager()
    {
        _ = tenantContext.CompanyId ?? throw new ForbiddenException("Company context is required.");

        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            throw new ForbiddenException("Only managers can manage face enrollment.");
        }
    }

    private void EnsureTenant() =>
        _ = tenantContext.CompanyId ?? throw new ForbiddenException("Company context is required.");
}
