using Microsoft.AspNetCore.Mvc;

namespace Taklifnoma.Api.Middleware;

public class CsrfProtectionMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Taklifnoma-Csrf";
    public const string HeaderExpectedValue = "1";

    private static readonly HashSet<string> StateChangingMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Patch,
        HttpMethods.Delete
    };

    public async Task InvokeAsync(HttpContext context)
    {
        // Custom headers like X-Taklifnoma-Csrf cannot be sent cross-site from browsers without CORS preflight approval,
        // and CORS is completely disabled. Along with Origin verification, this provides defense-in-depth CSRF protection
        // without session-bound anti-forgery tokens.
        if (StateChangingMethods.Contains(context.Request.Method))
        {
            var path = context.Request.Path.Value ?? string.Empty;
            if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) &&
                !path.StartsWith("/api/public/", StringComparison.OrdinalIgnoreCase))
            {
                // Reject if an Origin header is present and does not match the request scheme + host + port
                if (context.Request.Headers.TryGetValue("Origin", out var originValues) &&
                    !string.IsNullOrWhiteSpace(originValues))
                {
                    var originString = originValues.ToString();
                    if (!Uri.TryCreate(originString, UriKind.Absolute, out var originUri) ||
                        !string.Equals(originUri.Scheme, context.Request.Scheme, StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(originUri.Authority, context.Request.Host.Value, StringComparison.OrdinalIgnoreCase))
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        context.Response.ContentType = "application/problem+json";
                        await context.Response.WriteAsJsonAsync(new ProblemDetails
                        {
                            Status = StatusCodes.Status403Forbidden,
                            Title = "Forbidden",
                            Detail = "Cross-origin request rejected."
                        }, options: null, contentType: "application/problem+json");
                        return;
                    }
                }

                // Check for required custom CSRF header
                if (!context.Request.Headers.TryGetValue(HeaderName, out var csrfValues) ||
                    csrfValues != HeaderExpectedValue)
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsJsonAsync(new ProblemDetails
                    {
                        Status = StatusCodes.Status403Forbidden,
                        Title = "Forbidden",
                        Detail = $"Missing or invalid {HeaderName} header."
                    }, options: null, contentType: "application/problem+json");
                    return;
                }
            }
        }

        await next(context);
    }
}
