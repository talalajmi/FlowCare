using FlowCare.Application.Common.Models;

namespace FlowCare.Application.Common.Exceptions;

public class NotFoundException(string entityName, string id)
    : Exception($"{entityName} with ID '{id}' not found") { }

public class ForbiddenException(
    string message = "You do not have permission to perform this action"
) : Exception(message) { }

public class ConflictException(string message) : Exception(message) { }

public class ValidationException(List<FieldError> errors) : Exception("Validation failed")
{
    public List<FieldError> Errors { get; } = errors;
}

public class RateLimitExceededException(string message) : Exception(message) { }
