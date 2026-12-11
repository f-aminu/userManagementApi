using System.Diagnostics;

/// <summary>
/// Audit log: one line when a request arrives and one when its response is done,
/// with HTTP method, path, status code and duration. No bodies, query strings or tokens are logged.
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var method = context.Request.Method;
        var path = context.Request.Path.Value;

        _logger.LogInformation("Incoming request: {Method} {Path}", method, path);

        var stopwatch = Stopwatch.StartNew();
        var statusCode = StatusCodes.Status500InternalServerError; // reported if an exception escapes

        try
        {
            await _next(context);
            statusCode = context.Response.StatusCode;
        }
        finally
        {
            stopwatch.Stop();
            _logger.LogInformation(
                "Outgoing response: {Method} {Path} -> {StatusCode} in {ElapsedMs} ms",
                method, path, statusCode, stopwatch.ElapsedMilliseconds);
        }
    }
}