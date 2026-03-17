using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.ServiceTypes.Queries.ListServicesByBranch;

public class ListServicesByBranchQueryHandler(IAppDbContext context)
    : IRequestHandler<ListServicesByBranchQuery, PagedResult<ServiceTypeDto>>
{
    private readonly IAppDbContext _context = context;

    public async Task<PagedResult<ServiceTypeDto>> Handle(
        ListServicesByBranchQuery request,
        CancellationToken ct
    )
    {
        var query = _context.ServiceTypes.Where(s => s.BranchId == request.BranchId && s.IsActive);

        if (!string.IsNullOrWhiteSpace(request.Term))
        {
            var term = request.Term.ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(term)
                || (s.Description != null && s.Description.ToLower().Contains(term))
            );
        }

        var total = await query.CountAsync(ct);

        var results = await query
            .OrderBy(s => s.Name)
            .Skip((request.Page - 1) * request.Size)
            .Take(request.Size)
            .Select(s => new ServiceTypeDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                BranchId = s.BranchId,
                IsActive = s.IsActive,
            })
            .ToListAsync(ct);

        return new PagedResult<ServiceTypeDto>
        {
            Results = results,
            Total = total,
            Page = request.Page,
            Size = request.Size,
        };
    }
}
