using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Domain.Enums;

namespace FlowCare.Application.Common.Models;

public static class BranchAccessGuard
{
    /// <summary>
    /// Throws ForbiddenException if a Branch Manager tries to access data from a different branch.
    /// Admins pass through. Staff checks their own branch.
    /// </summary>
    public static void Enforce(ICurrentUserService currentUser, string targetBranchId)
    {
        if (currentUser.Role == RoleType.ADMIN)
            return;

        if (currentUser.BranchId != targetBranchId)
        {
            throw new ForbiddenException(
                $"You do not have permission to access data in branch '{targetBranchId}'"
            );
        }
    }

    /// <summary>
    /// Returns the branch ID to filter by, or null if admin (meaning no filter needed).
    /// </summary>
    public static string? GetBranchFilter(ICurrentUserService currentUser)
    {
        if (currentUser.Role == RoleType.ADMIN)
            return null;

        return currentUser.BranchId;
    }
}
