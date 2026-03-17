using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Interfaces;
using FlowCare.Application.Common.Models;
using FlowCare.Domain.Entities;
using FlowCare.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FlowCare.Application.Auth.Commands.RegisterCustomer;

public class RegisterCustomerCommandHandler(IAppDbContext context, IFileStorageService fileStorage)
    : IRequestHandler<RegisterCustomerCommand, RegisterCustomerResponse>
{
    private readonly IAppDbContext _context = context;
    private readonly IFileStorageService _fileStorage = fileStorage;

    public async Task<RegisterCustomerResponse> Handle(
        RegisterCustomerCommand request,
        CancellationToken ct
    )
    {
        if (await _context.Users.AnyAsync(u => u.Username == request.Username, ct))
            throw new ConflictException($"Username '{request.Username}' is already taken");

        if (await _context.Users.AnyAsync(u => u.Email == request.Email, ct))
            throw new ConflictException($"Email '{request.Email}' is already registered");

        var userId = IdGenerator.NewCustomerId();
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        var key = $"{userId}/{request.IdImageFileName}";
        await _fileStorage.UploadAsync(
            StorageBuckets.CustomerIds,
            key,
            request.IdImageStream!,
            request.IdImageContentType!,
            ct
        );

        var user = new User
        {
            Id = userId,
            Username = request.Username,
            PasswordHash = passwordHash,
            FullName = request.FullName,
            Email = request.Email,
            Phone = request.Phone,
            Role = RoleType.CUSTOMER,
            BranchId = null,
            IdImagePath = key,
            IsActive = true,
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync(ct);

        return new RegisterCustomerResponse
        {
            Id = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email,
        };
    }
}
