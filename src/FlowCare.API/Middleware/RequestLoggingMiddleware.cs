using System.Diagnostics;

namespace FlowCare.API.Middleware;

public class RequestLoggingMiddleware(
    RequestDelegate next,
    ILogger<RequestLoggingMiddleware> logger
)
{
    private readonly RequestDelegate _next = next;
    private readonly ILogger<RequestLoggingMiddleware> _logger = logger;

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var method = context.Request.Method;
        var path = context.Request.Path;

        try
        {
            await _next(context);
            stopwatch.Stop();

            var statusCode = context.Response.StatusCode;
            var level =
                statusCode >= 500 ? LogLevel.Error
                : statusCode >= 400 ? LogLevel.Warning
                : LogLevel.Information;

            _logger.Log(
                level,
                "{Method} {Path} → {StatusCode} ({Duration}ms)",
                method,
                path,
                statusCode,
                stopwatch.ElapsedMilliseconds
            );
        }
        catch (Exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                "{Method} {Path} → EXCEPTION ({Duration}ms)",
                method,
                path,
                stopwatch.ElapsedMilliseconds
            );
            throw;
        }
    }
}
