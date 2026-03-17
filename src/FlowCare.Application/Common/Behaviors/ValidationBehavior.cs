using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Models;
using FluentValidation;
using MediatR;

namespace FlowCare.Application.Common.Behaviors;

public class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators = validators;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken
    )
    {
        if (!_validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);

        var validationResults = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, cancellationToken))
        );

        var errors = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f != null)
            .Select(f => new FieldError { Field = f.PropertyName, Message = f.ErrorMessage })
            .ToList();

        if (errors.Count != 0)
            throw new Exceptions.ValidationException(errors);

        return await next();
    }
}
