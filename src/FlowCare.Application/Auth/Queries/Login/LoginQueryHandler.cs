using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Auth.Queries.Login;

public class LoginQueryHandler(IAppDbContext context, ICurrentUserService currentUser)
    : IRequestHandler<LoginQuery, LoginResponse>
{
    private readonly IAppDbContext _context = context;
    private readonly ICurrentUserService _currentUser = currentUser;

    public async Task<LoginResponse> Handle(LoginQuery request, CancellationToken ct)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == _currentUser.UserId, ct);
        if (user == null)
            throw new NotFoundException("User", _currentUser.UserId ?? "unknown");

        return new LoginResponse
        {
            Id = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role.ToString(),
            BranchId = user.BranchId,
        };
    }
}
