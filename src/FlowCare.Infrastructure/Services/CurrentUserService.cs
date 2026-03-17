using System.Security.Claims;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace FlowCare.Infrastructure.Services;

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    public string? UserId => _httpContextAccessor.HttpContext?.User?.FindFirstValue("UserId");
    public string? Username =>
        _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Name);
    public RoleType? Role =>
        Enum.TryParse<RoleType>(
            _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Role),
            out var role
        )
            ? role
            : null;
    public string? BranchId => _httpContextAccessor.HttpContext?.User?.FindFirstValue("BranchId");
    public bool IsAuthenticated =>
        _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;
}
