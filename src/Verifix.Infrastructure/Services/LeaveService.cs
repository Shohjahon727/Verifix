using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;
using Verifix.Application.DTOs.Leaves;
using Verifix.Application.Interfaces;
using Verifix.Application.Interfaces.Services;
using Verifix.Application.Mapping;
using Verifix.Domain.Entities;
using Verifix.Domain.Enums;
using Verifix.Infrastructure.Utilities;

namespace Verifix.Infrastructure.Services;

public class LeaveService(
    IApplicationDbContext dbContext,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService,
    IMapper mapper) : ILeaveService
{
    public async Task<PagedResult<LeaveRequestDto>> GetRequestsAsync(
        LeaveRequestQuery query,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var requestsQuery = dbContext.LeaveRequests
            .AsNoTracking()
            .Include(l => l.Employee)
            .AsQueryable();

        requestsQuery = await ApplyEmployeeScopeAsync(requestsQuery, query.EmployeeId, cancellationToken);

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = MappingProfile.ParseEnum<LeaveRequestStatus>(query.Status);
            requestsQuery = requestsQuery.Where(l => l.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.LeaveType))
        {
            var leaveType = MappingProfile.ParseEnum<LeaveType>(query.LeaveType);
            requestsQuery = requestsQuery.Where(l => l.LeaveType == leaveType);
        }

        if (query.From.HasValue)
        {
            requestsQuery = requestsQuery.Where(l => l.EndDate >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            requestsQuery = requestsQuery.Where(l => l.StartDate <= query.To.Value);
        }

        var totalCount = await requestsQuery.CountAsync(cancellationToken);
        var items = await requestsQuery
            .OrderByDescending(l => l.SubmittedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<LeaveRequestDto>
        {
            Items = mapper.Map<List<LeaveRequestDto>>(items),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<LeaveRequestDto> GetRequestByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var request = await GetRequestWithEmployeeAsync(id, cancellationToken)
            ?? throw new NotFoundException("Leave request not found.");

        await EnsureCanAccessEmployeeAsync(request.EmployeeId, cancellationToken);
        return mapper.Map<LeaveRequestDto>(request);
    }

    public async Task<LeaveRequestDto> CreateRequestAsync(
        CreateLeaveRequest request,
        CancellationToken cancellationToken = default)
    {
        var companyId = EnsureTenant();
        var leaveType = MappingProfile.ParseEnum<LeaveType>(request.LeaveType);
        var totalDays = LeaveHelper.CalculateInclusiveDays(request.StartDate, request.EndDate);

        await EnsureEmployeeExistsAsync(request.EmployeeId, cancellationToken);
        await EnsureCanCreateForEmployeeAsync(request.EmployeeId, cancellationToken);
        await EnsureNoOverlappingLeaveAsync(request.EmployeeId, request.StartDate, request.EndDate, null, cancellationToken);

        if (LeaveHelper.RequiresBalanceCheck(leaveType))
        {
            await ReservePendingDaysAsync(
                companyId,
                request.EmployeeId,
                leaveType,
                request.StartDate.Year,
                totalDays,
                cancellationToken);
        }

        var leaveRequest = new LeaveRequest
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            EmployeeId = request.EmployeeId,
            LeaveType = leaveType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            TotalDays = totalDays,
            Reason = request.Reason?.Trim(),
            Status = LeaveRequestStatus.Pending,
            SubmittedAt = DateTime.UtcNow
        };

        dbContext.Add(leaveRequest);
        await dbContext.SaveChangesAsync(cancellationToken);

        leaveRequest = await GetRequestWithEmployeeAsync(leaveRequest.Id, cancellationToken);
        return mapper.Map<LeaveRequestDto>(leaveRequest!);
    }

    public async Task<LeaveRequestDto> ApproveAsync(
        Guid id,
        ReviewLeaveRequest request,
        CancellationToken cancellationToken = default)
    {
        RolePolicy.EnsureCanManageWorkforce(tenantContext.Role);
        EnsureTenant();

        var leaveRequest = await dbContext.LeaveRequests
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException("Leave request not found.");

        if (leaveRequest.Status != LeaveRequestStatus.Pending)
        {
            throw new AppException("Only pending requests can be approved.");
        }

        if (LeaveHelper.RequiresBalanceCheck(leaveRequest.LeaveType))
        {
            await FinalizeApprovalBalanceAsync(leaveRequest, cancellationToken);
        }

        leaveRequest.Status = LeaveRequestStatus.Approved;
        leaveRequest.ReviewedByUserId = currentUserService.UserId;
        leaveRequest.ReviewedAt = DateTime.UtcNow;
        leaveRequest.ReviewNotes = request.ReviewNotes?.Trim();

        dbContext.Update(leaveRequest);
        await dbContext.SaveChangesAsync(cancellationToken);

        leaveRequest = await GetRequestWithEmployeeAsync(leaveRequest.Id, cancellationToken);
        return mapper.Map<LeaveRequestDto>(leaveRequest!);
    }

    public async Task<LeaveRequestDto> RejectAsync(
        Guid id,
        ReviewLeaveRequest request,
        CancellationToken cancellationToken = default)
    {
        RolePolicy.EnsureCanManageWorkforce(tenantContext.Role);
        EnsureTenant();

        var leaveRequest = await dbContext.LeaveRequests
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException("Leave request not found.");

        if (leaveRequest.Status != LeaveRequestStatus.Pending)
        {
            throw new AppException("Only pending requests can be rejected.");
        }

        if (LeaveHelper.RequiresBalanceCheck(leaveRequest.LeaveType))
        {
            await ReleasePendingDaysAsync(leaveRequest, cancellationToken);
        }

        leaveRequest.Status = LeaveRequestStatus.Rejected;
        leaveRequest.ReviewedByUserId = currentUserService.UserId;
        leaveRequest.ReviewedAt = DateTime.UtcNow;
        leaveRequest.ReviewNotes = request.ReviewNotes?.Trim();

        dbContext.Update(leaveRequest);
        await dbContext.SaveChangesAsync(cancellationToken);

        leaveRequest = await GetRequestWithEmployeeAsync(leaveRequest.Id, cancellationToken);
        return mapper.Map<LeaveRequestDto>(leaveRequest!);
    }

    public async Task<LeaveRequestDto> CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureTenant();

        var leaveRequest = await dbContext.LeaveRequests
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException("Leave request not found.");

        if (leaveRequest.Status != LeaveRequestStatus.Pending)
        {
            throw new AppException("Only pending requests can be cancelled.");
        }

        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            await EnsureCanAccessEmployeeAsync(leaveRequest.EmployeeId, cancellationToken);
        }

        if (LeaveHelper.RequiresBalanceCheck(leaveRequest.LeaveType))
        {
            await ReleasePendingDaysAsync(leaveRequest, cancellationToken);
        }

        leaveRequest.Status = LeaveRequestStatus.Cancelled;
        dbContext.Update(leaveRequest);
        await dbContext.SaveChangesAsync(cancellationToken);

        leaveRequest = await GetRequestWithEmployeeAsync(leaveRequest.Id, cancellationToken);
        return mapper.Map<LeaveRequestDto>(leaveRequest!);
    }

    public async Task<IReadOnlyList<LeaveBalanceDto>> GetBalancesAsync(
        Guid employeeId,
        int? year,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant();
        await EnsureCanAccessEmployeeAsync(employeeId, cancellationToken);

        var targetYear = year ?? DateTime.UtcNow.Year;
        var balances = await dbContext.LeaveBalances
            .AsNoTracking()
            .Include(b => b.Employee)
            .Where(b => b.EmployeeId == employeeId && b.Year == targetYear)
            .OrderBy(b => b.LeaveType)
            .ToListAsync(cancellationToken);

        return mapper.Map<List<LeaveBalanceDto>>(balances);
    }

    public async Task<LeaveBalanceDto> UpsertBalanceAsync(
        UpsertLeaveBalanceRequest request,
        CancellationToken cancellationToken = default)
    {
        RolePolicy.EnsureCanManageWorkforce(tenantContext.Role);
        var companyId = EnsureTenant();
        var leaveType = MappingProfile.ParseEnum<LeaveType>(request.LeaveType);

        await EnsureEmployeeExistsAsync(request.EmployeeId, cancellationToken);

        var balance = await dbContext.LeaveBalances
            .Include(b => b.Employee)
            .FirstOrDefaultAsync(b =>
                b.EmployeeId == request.EmployeeId &&
                b.LeaveType == leaveType &&
                b.Year == request.Year,
                cancellationToken);

        if (balance is null)
        {
            balance = new LeaveBalance
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                EmployeeId = request.EmployeeId,
                LeaveType = leaveType,
                Year = request.Year,
                AllocatedDays = request.AllocatedDays
            };
            dbContext.Add(balance);
        }
        else
        {
            if (request.AllocatedDays < balance.UsedDays + balance.PendingDays)
            {
                throw new AppException("Allocated days cannot be less than used and pending days.");
            }

            balance.AllocatedDays = request.AllocatedDays;
            dbContext.Update(balance);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return mapper.Map<LeaveBalanceDto>(balance);
    }

    private async Task ReservePendingDaysAsync(
        Guid companyId,
        Guid employeeId,
        LeaveType leaveType,
        int year,
        int days,
        CancellationToken cancellationToken)
    {
        var balance = await GetOrCreateBalanceAsync(companyId, employeeId, leaveType, year, cancellationToken);

        if (balance.RemainingDays < days)
        {
            throw new AppException($"Insufficient leave balance. Remaining: {balance.RemainingDays} days.");
        }

        balance.PendingDays += days;
        dbContext.Update(balance);
    }

    private async Task FinalizeApprovalBalanceAsync(LeaveRequest request, CancellationToken cancellationToken)
    {
        var balance = await GetOrCreateBalanceAsync(
            request.CompanyId,
            request.EmployeeId,
            request.LeaveType,
            request.StartDate.Year,
            cancellationToken);

        balance.PendingDays -= request.TotalDays;
        balance.UsedDays += request.TotalDays;
        dbContext.Update(balance);
    }

    private async Task ReleasePendingDaysAsync(LeaveRequest request, CancellationToken cancellationToken)
    {
        var balance = await dbContext.LeaveBalances
            .FirstOrDefaultAsync(b =>
                b.EmployeeId == request.EmployeeId &&
                b.LeaveType == request.LeaveType &&
                b.Year == request.StartDate.Year,
                cancellationToken);

        if (balance is not null)
        {
            balance.PendingDays -= request.TotalDays;
            dbContext.Update(balance);
        }
    }

    private async Task<LeaveBalance> GetOrCreateBalanceAsync(
        Guid companyId,
        Guid employeeId,
        LeaveType leaveType,
        int year,
        CancellationToken cancellationToken)
    {
        var balance = await dbContext.LeaveBalances
            .FirstOrDefaultAsync(b =>
                b.EmployeeId == employeeId &&
                b.LeaveType == leaveType &&
                b.Year == year,
                cancellationToken);

        if (balance is not null)
        {
            return balance;
        }

        var defaultAllocation = leaveType == LeaveType.Annual ? 15m : 0m;
        balance = new LeaveBalance
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            EmployeeId = employeeId,
            LeaveType = leaveType,
            Year = year,
            AllocatedDays = defaultAllocation
        };

        dbContext.Add(balance);
        return balance;
    }

    private async Task EnsureNoOverlappingLeaveAsync(
        Guid employeeId,
        DateOnly startDate,
        DateOnly endDate,
        Guid? excludeRequestId,
        CancellationToken cancellationToken)
    {
        var query = dbContext.LeaveRequests.Where(l =>
            l.EmployeeId == employeeId &&
            (l.Status == LeaveRequestStatus.Pending || l.Status == LeaveRequestStatus.Approved) &&
            l.StartDate <= endDate &&
            l.EndDate >= startDate);

        if (excludeRequestId.HasValue)
        {
            query = query.Where(l => l.Id != excludeRequestId.Value);
        }

        if (await query.AnyAsync(cancellationToken))
        {
            throw new ConflictException("Leave dates overlap with an existing request.");
        }
    }

    private async Task<IQueryable<LeaveRequest>> ApplyEmployeeScopeAsync(
        IQueryable<LeaveRequest> query,
        Guid? employeeId,
        CancellationToken cancellationToken)
    {
        if (employeeId.HasValue)
        {
            await EnsureCanAccessEmployeeAsync(employeeId.Value, cancellationToken);
            return query.Where(l => l.EmployeeId == employeeId.Value);
        }

        if (!RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            var ownEmployeeId = await GetCurrentEmployeeIdAsync(cancellationToken)
                ?? throw new ForbiddenException("Employee profile is not linked to your account.");

            return query.Where(l => l.EmployeeId == ownEmployeeId);
        }

        return query;
    }

    private async Task EnsureCanCreateForEmployeeAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        if (RolePolicy.CanManageWorkforce(tenantContext.Role))
        {
            return;
        }

        await EnsureCanAccessEmployeeAsync(employeeId, cancellationToken);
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

    private async Task<LeaveRequest?> GetRequestWithEmployeeAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.LeaveRequests
            .AsNoTracking()
            .Include(l => l.Employee)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    private Guid EnsureTenant() =>
        tenantContext.CompanyId ?? throw new ForbiddenException("Company context is required.");
}
