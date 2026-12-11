/// <summary>
/// Outermost middleware. Catches unhandled exceptions and makes every error response
/// look the same: { "error": "..." }.
/// </summary>
public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);

            // Framework and endpoint errors such as 404 or 415 can leave an empty body.
            // Give them the same JSON shape as every other error.
            if (context.Response.StatusCode >= 400
                && !context.Response.HasStarted
                && context.Response.ContentLength is null
                && string.IsNullOrEmpty(context.Response.ContentType))
            {
                await context.Response.WriteAsJsonAsync(new { error = DefaultMessage(context.Response.StatusCode) });
            }
        }
        catch (BadHttpRequestException ex)
        {
            // Malformed JSON, bad route values and similar client mistakes are 4xx, not 500
            await WriteErrorAsync(context, ex.StatusCode, DefaultMessage(ex.StatusCode));
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client disconnected, so there is nobody to respond to
        }
        catch (Exception ex)
        {
            // Full details go to the log only; the client gets a generic message
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError, "Internal server error.");
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string message)
    {
        if (context.Response.HasStarted)
            return; // too late to change the response

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new { error = message });
    }

    private static string DefaultMessage(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "Bad request.",
        StatusCodes.Status401Unauthorized => "Unauthorized.",
        StatusCodes.Status403Forbidden => "Forbidden.",
        StatusCodes.Status404NotFound => "Resource not found.",
        StatusCodes.Status405MethodNotAllowed => "Method not allowed.",
        StatusCodes.Status415UnsupportedMediaType => "Unsupported media type.",
        >= 500 => "Internal server error.",
        _ => "Request failed."
    };
}