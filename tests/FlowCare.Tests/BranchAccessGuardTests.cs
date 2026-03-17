using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Enums;
using NSubstitute;

namespace FlowCare.Tests;

public class BranchAccessGuardTests
{
    [Fact]
    public void Enforce_AdminAccessingAnyBranch_NoException()
    {
        var user = Substitute.For<ICurrentUserService>();
        user.Role.Returns(RoleType.ADMIN);
        user.BranchId.Returns("br_muscat_001");

        var exception = Record.Exception(() => BranchAccessGuard.Enforce(user, "br_suhar_001"));

        Assert.Null(exception);
    }

    [Fact]
    public void Enforce_ManagerAccessingOwnBranch_NoException()
    {
        var user = Substitute.For<ICurrentUserService>();
        user.Role.Returns(RoleType.BRANCH_MANAGER);
        user.BranchId.Returns("br_muscat_001");

        var exception = Record.Exception(() => BranchAccessGuard.Enforce(user, "br_muscat_001"));

        Assert.Null(exception);
    }

    [Fact]
    public void Enforce_ManagerAccessingDifferentBranch_ThrowsForbidden()
    {
        var user = Substitute.For<ICurrentUserService>();
        user.Role.Returns(RoleType.BRANCH_MANAGER);
        user.BranchId.Returns("br_muscat_001");

        Assert.Throws<ForbiddenException>(() => BranchAccessGuard.Enforce(user, "br_suhar_001"));
    }

    [Fact]
    public void GetBranchFilter_Admin_ReturnsNull()
    {
        var user = Substitute.For<ICurrentUserService>();
        user.Role.Returns(RoleType.ADMIN);

        var result = BranchAccessGuard.GetBranchFilter(user);

        Assert.Null(result);
    }

    [Fact]
    public void GetBranchFilter_Manager_ReturnsBranchId()
    {
        var user = Substitute.For<ICurrentUserService>();
        user.Role.Returns(RoleType.BRANCH_MANAGER);
        user.BranchId.Returns("br_muscat_001");

        var result = BranchAccessGuard.GetBranchFilter(user);

        Assert.Equal("br_muscat_001", result);
    }
}
