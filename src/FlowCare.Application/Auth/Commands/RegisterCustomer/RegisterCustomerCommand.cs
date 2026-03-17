using MediatR;

namespace FlowCare.Application.Auth.Commands.RegisterCustomer;

public class RegisterCustomerCommand : IRequest<RegisterCustomerResponse>
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public Stream? IdImageStream { get; set; }
    public string? IdImageFileName { get; set; }
    public string? IdImageContentType { get; set; }
}

public class RegisterCustomerResponse
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
