using Microsoft.eShopWeb.Web.Configuration;
using Microsoft.Extensions.Options;

namespace Microsoft.eShopWeb.Web;

/// <summary>
/// Adds browser security headers to every response, including the Content Security Policy.
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _contentSecurityPolicy;

    public SecurityHeadersMiddleware(RequestDelegate next, IOptions<BaseUrlConfiguration> baseUrls, IWebHostEnvironment environment)
    {
        _next = next;
        _contentSecurityPolicy = BuildContentSecurityPolicy(baseUrls.Value.ApiBase, environment.IsDevelopment());
    }

    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.ContentSecurityPolicy = _contentSecurityPolicy;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "accelerometer=(), camera=(), geolocation=(), gyroscope=(), microphone=(), payment=(), usb=()";
        headers["Cross-Origin-Opener-Policy"] = "same-origin";
        headers["Cross-Origin-Resource-Policy"] = "same-origin";

        return _next(context);
    }

    public static string BuildContentSecurityPolicy(string? apiBaseUrl, bool isDevelopment)
    {
        // The Blazor admin panel calls the public API from the browser
        var connectSources = "'self'";
        if (Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri))
        {
            connectSources += $" {apiUri.GetLeftPart(UriPartial.Authority)}";
        }
        if (isDevelopment)
        {
            // Hot reload and the WebAssembly debug proxy use web sockets on other local ports
            connectSources += " ws: wss:";
        }

        return string.Join("; ",
            "default-src 'self'",
            // 'wasm-unsafe-eval' lets the Blazor WebAssembly runtime compile; inline script stays blocked
            "script-src 'self' 'wasm-unsafe-eval'",
            // Blazor components and Bootstrap set inline style attributes
            "style-src 'self' 'unsafe-inline'",
            "img-src 'self' data:",
            "font-src 'self'",
            $"connect-src {connectSources}",
            "object-src 'none'",
            "base-uri 'self'",
            "form-action 'self'",
            "frame-ancestors 'none'");
    }
}
