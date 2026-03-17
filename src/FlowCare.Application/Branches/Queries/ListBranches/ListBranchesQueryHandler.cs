using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Branches.Queries.ListBranches;

public class ListBranchesQueryHandler(IAppDbContext context)
    : IRequestHandler<ListBranchesQuery, PagedResult<BranchDto>>
{
    private readonly IAppDbContext _context = context;

    public async Task<PagedResult<BranchDto>> Handle(
        ListBranchesQuery request,
        CancellationToken ct
    )
    {
        var query = _context.Branches.Where(b => b.IsActive);

        if (!string.IsNullOrWhiteSpace(request.Term))
        {
            var term = request.Term.ToLower();
            query = query.Where(b =>
                b.Name.ToLower().Contains(term)
                || b.City.ToLower().Contains(term)
                || b.Address.ToLower().Contains(term)
            );
        }

        var total = await query.CountAsync(ct);

        var results = await query
            .OrderBy(b => b.Name)
            .Skip((request.Page - 1) * request.Size)
            .Take(request.Size)
            .Select(b => new BranchDto
            {
                Id = b.Id,
                Name = b.Name,
                City = b.City,
                Address = b.Address,
                Timezone = b.Timezone,
                IsActive = b.IsActive,
            })
            .ToListAsync(ct);

        return new PagedResult<BranchDto>
        {
            Results = results,
            Total = total,
            Page = request.Page,
            Size = request.Size,
        };
    }
}
