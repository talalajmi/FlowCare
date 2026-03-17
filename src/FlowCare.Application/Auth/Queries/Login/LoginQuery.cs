using MediatR;

namespace FlowCare.Application.Auth.Queries.Login;

public record LoginQuery : IRequest<LoginResponse>;

public class LoginResponse
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? BranchId { get; set; }
}
