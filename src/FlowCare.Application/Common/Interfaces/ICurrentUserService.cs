using FlowCare.Domain.Enums;

namespace FlowCare.Application.Common.Interfaces;

public interface ICurrentUserService
{
    string? UserId { get; }
    string? Username { get; }
    RoleType? Role { get; }
    string? BranchId { get; }
    bool IsAuthenticated { get; }
}
