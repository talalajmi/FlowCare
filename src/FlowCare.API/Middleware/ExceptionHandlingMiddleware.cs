using System.Text.Json;
using FlowCare.Application.Common.Exceptions;
using FlowCare.Application.Common.Models;

namespace FlowCare.API.Middleware;

public class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger
)
{
    private readonly RequestDelegate _next = next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger = logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = context.TraceIdentifier;
        var timestamp = DateTimeOffset.UtcNow;

        var (statusCode, message, errors) = exception switch
        {
            ValidationException validationEx => (
                StatusCodes.Status400BadRequest,
                validationEx.Message,
                validationEx.Errors
            ),
            NotFoundException notFoundEx => (
                StatusCodes.Status404NotFound,
                notFoundEx.Message,
                new List<FieldError>()
            ),
            ForbiddenException forbiddenEx => (
                StatusCodes.Status403Forbidden,
                forbiddenEx.Message,
                new List<FieldError>()
            ),
            ConflictException conflictEx => (
                StatusCodes.Status409Conflict,
                conflictEx.Message,
                new List<FieldError>()
            ),
            RateLimitExceededException rateLimitEx => (
                StatusCodes.Status429TooManyRequests,
                rateLimitEx.Message,
                new List<FieldError>()
            ),
            _ => (
                StatusCodes.Status500InternalServerError,
                "An unexpected error occurred",
                new List<FieldError>()
            ),
        };

        _logger.LogError(
            exception,
            "An exception occurred. TraceId: {TraceId}, StatusCode: {StatusCode}, Message: {Message}",
            traceId,
            statusCode,
            exception.Message
        );

        var response = new ApiResponse
        {
            Success = false,
            Message = message,
            Errors = errors,
            TraceId = traceId,
            Timestamp = timestamp,
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        var json = JsonSerializer.Serialize(response, JsonOptions);
        await context.Response.WriteAsync(json);
    }
}
