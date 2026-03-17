using System.Security.Claims;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FlowCare.API.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AuthorizeRoleAttribute(params RoleType[] roles) : Attribute, IAuthorizationFilter
{
    private readonly RoleType[] _roles = roles;

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor.EndpointMetadata.OfType<AllowAnonymousAttribute>().Any())
            return;

        var user = context.HttpContext.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            context.Result = CreateErrorResult(context, 401, "Authentication required");
            return;
        }

        var roleClaim = user.FindFirstValue(ClaimTypes.Role);
        if (
            roleClaim == null
            || !Enum.TryParse<RoleType>(roleClaim, out var userRole)
            || !_roles.Contains(userRole)
        )
        {
            context.Result = CreateErrorResult(
                context,
                403,
                "You do not have permission to access this resource"
            );
            return;
        }
    }

    private static JsonResult CreateErrorResult(
        AuthorizationFilterContext context,
        int statusCode,
        string message
    )
    {
        var response = new ApiResponse<object>
        {
            Success = false,
            Message = message,
            Data = null,
            Errors = [],
            TraceId = context.HttpContext.TraceIdentifier,
            Timestamp = DateTimeOffset.UtcNow,
        };
        return new JsonResult(response) { StatusCode = statusCode };
    }
}
