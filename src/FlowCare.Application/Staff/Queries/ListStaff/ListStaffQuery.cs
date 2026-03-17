using FlowCare.Application.Common.Models;
using MediatR;

namespace FlowCare.Application.Staff.Queries.ListStaff;

public record ListStaffQuery : IRequest<PagedResult<StaffDto>>
{
    public int Page { get; init; } = 1;
    public int Size { get; init; } = 20;
    public string? Term { get; init; }
}

public class StaffDto
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? BranchId { get; set; }
    public string? BranchName { get; set; }
    public bool IsActive { get; set; }
    public List<string> AssignedServices { get; set; } = [];
}
