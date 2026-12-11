using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Requires "Authorization: Bearer &lt;token&gt;" on every request except the OpenAPI document.
/// Valid tokens come from configuration (Auth:Tokens). Anything else gets 401.
/// </summary>
public class TokenAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TokenAuthenticationMiddleware> _logger;
    private readonly byte[][] _validTokens;

    public TokenAuthenticationMiddleware(
        RequestDelegate next,
        IConfiguration configuration,
        ILogger<TokenAuthenticationMiddleware> logger)
    {
        _next = next;
        _logger = logger;

        _validTokens = (configuration.GetSection("Auth:Tokens").Get<string[]>() ?? [])
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => Encoding.UTF8.GetBytes(t.Trim()))
            .ToArray();

        if (_validTokens.Length == 0)
            _logger.LogWarning("No tokens configured under Auth:Tokens. Every protected request will be rejected.");
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/openapi"))
        {
            await _next(context); // API description only; the OpenAPI endpoint exists in Development
            return;
        }

        if (TryGetBearerToken(context.Request, out var token) && IsValid(token))
        {
            await _next(context);
            return;
        }

        // The logging middleware sits after this one, so rejected requests must be logged here.
        // The token itself is never logged.
        _logger.LogWarning("Rejected unauthenticated request: {Method} {Path}", context.Request.Method, context.Request.Path);

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.Headers.WWWAuthenticate = "Bearer";
        await context.Response.WriteAsJsonAsync(new { error = "Unauthorized." });
    }

    private static bool TryGetBearerToken(HttpRequest request, out string token)
    {
        token = string.Empty;
        const string scheme = "Bearer ";

        var header = request.Headers.Authorization.ToString();
        if (!header.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
            return false;

        token = header[scheme.Length..].Trim();
        return token.Length > 0;
    }

    private bool IsValid(string token)
    {
        var candidate = Encoding.UTF8.GetBytes(token);
        var match = false;

        // Check every token and compare in fixed time, so response timing does not leak a match
        foreach (var valid in _validTokens)
            match |= CryptographicOperations.FixedTimeEquals(candidate, valid);

        return match;
    }
}