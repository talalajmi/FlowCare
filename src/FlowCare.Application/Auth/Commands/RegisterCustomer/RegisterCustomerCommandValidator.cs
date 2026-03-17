using FluentValidation;

namespace FlowCare.Application.Auth.Commands.RegisterCustomer;

public class RegisterCustomerCommandValidator : AbstractValidator<RegisterCustomerCommand>
{
    public RegisterCustomerCommandValidator()
    {
        RuleFor(x => x.Username).NotEmpty().MinimumLength(3).MaximumLength(100);

        RuleFor(x => x.Password).NotEmpty().MinimumLength(6);

        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);

        RuleFor(x => x.Email).NotEmpty().EmailAddress();

        RuleFor(x => x.IdImageStream).NotNull().WithMessage("ID image is required");

        RuleFor(x => x.IdImageContentType)
            .Must(ct => ct != null && new[] { "image/jpeg", "image/png", "image/jpg" }.Contains(ct))
            .WithMessage("ID image must be a JPEG or PNG file");
    }
}
