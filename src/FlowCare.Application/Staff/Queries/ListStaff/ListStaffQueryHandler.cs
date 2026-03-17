using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Staff.Queries.ListStaff;

public class ListStaffQueryHandler(IAppDbContext context, ICurrentUserService currentUser)
    : IRequestHandler<ListStaffQuery, PagedResult<StaffDto>>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<PagedResult<StaffDto>> Handle(ListStaffQuery request, CancellationToken ct)
    {
        var query = _context
            .Users.Include(u => u.Branch)
            .Include(u => u.StaffServiceTypes)
                .ThenInclude(sst => sst.ServiceType)
            .Where(u => u.Role == RoleType.STAFF);

        if (_currentUser.Role == RoleType.BRANCH_MANAGER)
            query = query.Where(u => u.BranchId == _currentUser.BranchId);

        if (!string.IsNullOrWhiteSpace(request.Term))
        {
            var term = request.Term.ToLower();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(term)
                || u.Email.ToLower().Contains(term)
                || u.Username.ToLower().Contains(term)
            );
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(u => u.FullName)
            .Skip((request.Page - 1) * request.Size)
            .Take(request.Size)
            .ToListAsync(ct);

        var results = items
            .Select(u => new StaffDto
            {
                Id = u.Id,
                Username = u.Username,
                FullName = u.FullName,
                Email = u.Email,
                Role = u.Role.ToString(),
                BranchId = u.BranchId,
                BranchName = u.Branch?.Name,
                IsActive = u.IsActive,
                AssignedServices = u.StaffServiceTypes.Select(sst => sst.ServiceType.Name).ToList(),
            })
            .ToList();

        return new PagedResult<StaffDto>
        {
            Results = results,
            Total = total,
            Page = request.Page,
            Size = request.Size,
        };
    }
}
