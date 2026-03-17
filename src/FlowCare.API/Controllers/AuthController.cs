using FlowCare.Application.Auth.Commands.RegisterCustomer;
using FlowCare.Application.Auth.Queries.Login;
using FlowCare.Application.Common.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowCare.API.Controllers;

[Route("api/v1/auth")]
public class AuthController(IMediator mediator) : BaseController
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// Authenticates a user via HTTP Basic Auth and returns their profile.
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login()
    {
        var result = await _mediator.Send(new LoginQuery());
        return OkResponse(result, "Login successful");
    }

    /// <summary>
    /// Registers a new customer account with an ID image upload.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromForm] RegisterCustomerRequest request)
    {
        if (request.IdImage == null || request.IdImage.Length == 0)
            return BadRequestResponse([
                new FieldError { Field = "IdImage", Message = "ID image is required" },
            ]);

        if (request.IdImage.Length > 5 * 1024 * 1024)
            return BadRequestResponse([
                new FieldError { Field = "IdImage", Message = "ID image must be less than 5MB" },
            ]);

        var command = new RegisterCustomerCommand
        {
            Username = request.Username,
            Password = request.Password,
            FullName = request.FullName,
            Email = request.Email,
            Phone = request.Phone,
            IdImageStream = request.IdImage.OpenReadStream(),
            IdImageFileName = request.IdImage.FileName,
            IdImageContentType = request.IdImage.ContentType,
        };

        var result = await _mediator.Send(command);
        return CreatedResponse(result, "Customer registered successfully");
    }
}

public class RegisterCustomerRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public IFormFile? IdImage { get; set; }
}
