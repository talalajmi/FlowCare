using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Admin.Queries.ListAuditLogs;

public class ListAuditLogsQueryHandler(IAppDbContext context, ICurrentUserService currentUser)
    : IRequestHandler<ListAuditLogsQuery, PagedResult<AuditLogDto>>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<PagedResult<AuditLogDto>> Handle(
        ListAuditLogsQuery request,
        CancellationToken ct
    )
    {
        var query = _context.AuditLogs.AsQueryable();

        if (_currentUser.Role == RoleType.BRANCH_MANAGER)
            query = query.Where(a => a.BranchId == _currentUser.BranchId);

        if (!string.IsNullOrWhiteSpace(request.Term))
        {
            var term = request.Term.ToLower();
            query = query.Where(a =>
                a.ActionType.ToString().ToLower().Contains(term)
                || a.EntityType.ToLower().Contains(term)
                || a.ActorRole.ToLower().Contains(term)
            );
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((request.Page - 1) * request.Size)
            .Take(request.Size)
            .Select(a => new AuditLogDto
            {
                Id = a.Id,
                ActionType = a.ActionType.ToString(),
                ActorId = a.ActorId,
                ActorRole = a.ActorRole,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                BranchId = a.BranchId,
                Metadata = a.Metadata,
                Timestamp = a.Timestamp,
            })
            .ToListAsync(ct);

        return new PagedResult<AuditLogDto>
        {
            Results = items,
            Total = total,
            Page = request.Page,
            Size = request.Size,
        };
    }
}
