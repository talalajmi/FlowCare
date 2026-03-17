using FlowCare.Application.Common.Models;
using MediatR;

namespace FlowCare.Application.ServiceTypes.Queries.ListServicesByBranch;

public record ListServicesByBranchQuery : IRequest<PagedResult<ServiceTypeDto>>
{
    public string BranchId { get; init; } = string.Empty;
    public int Page { get; init; } = 1;
    public int Size { get; init; } = 20;
    public string? Term { get; init; }
}

public class ServiceTypeDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public string BranchId { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
