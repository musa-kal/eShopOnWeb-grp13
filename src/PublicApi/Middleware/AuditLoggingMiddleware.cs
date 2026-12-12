using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Microsoft.eShopWeb.PublicApi.Middleware;

/// <summary>
/// Writes one audit record for every API request that can change data:
/// who called, what they called and how the API answered. Request bodies are never logged.
/// </summary>
public class AuditLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditLoggingMiddleware> _logger;

    public AuditLoggingMiddleware(RequestDelegate next, ILogger<AuditLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        finally
        {
            var method = context.Request.Method;
            if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && !HttpMethods.IsOptions(method))
            {
                _logger.LogInformation(
                    "API audit: user {User} from {RemoteIp} called {Method} {Path}, status {StatusCode}, trace {TraceId}",
                    context.User.Identity?.Name ?? "anonymous",
                    context.Connection.RemoteIpAddress,
                    method.ReplaceLineEndings(string.Empty),
                    // Line breaks are removed so a crafted URL cannot forge log entries
                    (context.Request.Path.Value ?? string.Empty).ReplaceLineEndings(string.Empty),
                    context.Response.StatusCode,
                    context.TraceIdentifier);
            }
        }
    }
}
