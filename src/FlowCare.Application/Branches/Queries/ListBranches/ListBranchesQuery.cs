using FlowCare.Application.Common.Models;
using MediatR;

namespace FlowCare.Application.Branches.Queries.ListBranches;

public record ListBranchesQuery : IRequest<PagedResult<BranchDto>>
{
    public int Page { get; init; } = 1;
    public int Size { get; init; } = 20;
    public string? Term { get; init; }
}

public class BranchDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Timezone { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
