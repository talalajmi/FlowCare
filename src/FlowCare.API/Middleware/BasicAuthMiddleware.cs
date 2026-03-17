using System.Security.Claims;
using System.Text;
using System.Text.Json;
using FlowCare.Application.Common.Models;
using FlowCare.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.API.Middleware;

public class BasicAuthMiddleware(RequestDelegate next)
{
    private readonly RequestDelegate _next = next;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public async Task InvokeAsync(HttpContext httpContext)
    {
        // Skip auth for endpoints marked [AllowAnonymous]
        var endpoint = httpContext.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            await _next(httpContext);
            return;
        }

        var authHeader = httpContext.Request.Headers.Authorization.FirstOrDefault();
        if (
            authHeader == null
            || !authHeader.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase)
        )
        {
            await WriteUnauthorizedAsync(httpContext, "Authentication required");
            return;
        }

        string? username;
        string? password;
        try
        {
            var encoded = authHeader["Basic ".Length..].Trim();
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
            var colonIndex = decoded.IndexOf(':');
            if (colonIndex < 0)
            {
                await WriteUnauthorizedAsync(httpContext, "Invalid credentials");
                return;
            }
            username = decoded[..colonIndex];
            password = decoded[(colonIndex + 1)..];
        }
        catch
        {
            await WriteUnauthorizedAsync(httpContext, "Invalid credentials");
            return;
        }

        var dbContext = httpContext.RequestServices.GetRequiredService<AppDbContext>();
        var user = await dbContext
            .Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == username);

        if (user == null || !user.IsActive)
        {
            await WriteUnauthorizedAsync(httpContext, "Invalid credentials");
            return;
        }

        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            await WriteUnauthorizedAsync(httpContext, "Invalid credentials");
            return;
        }

        var claims = new[]
        {
            new Claim("UserId", user.Id),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("BranchId", user.BranchId ?? string.Empty),
        };

        var identity = new ClaimsIdentity(claims, "Basic");
        var principal = new ClaimsPrincipal(identity);
        httpContext.User = principal;

        await _next(httpContext);
    }

    private static async Task WriteUnauthorizedAsync(HttpContext httpContext, string message)
    {
        var response = new ApiResponse
        {
            Success = false,
            Message = message,
            Data = null,
            Errors = [],
            TraceId = httpContext.TraceIdentifier,
            Timestamp = DateTimeOffset.UtcNow,
        };

        httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
        httpContext.Response.ContentType = "application/json";
        httpContext.Response.Headers.WWWAuthenticate = "Basic realm=\"FlowCare\"";

        await httpContext.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}
