using System.Diagnostics;

namespace InvenToko.Api.Middleware;

// nyatet setiap request: method, path, status, lama proses, user, traceId
// query string, header, dan body sengaja ga dicatat biar token/password ga masuk log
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
        // request ke halaman swagger ga usah dicatat, bikin log rame aja
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var status = context.Response.StatusCode;
            var user = context.User.Identity?.IsAuthenticated == true ? context.User.Identity.Name : "anonim";

            // 5xx = error, 4xx = warning, sisanya info
            var level = status >= 500 ? LogLevel.Error : status >= 400 ? LogLevel.Warning : LogLevel.Information;

            _logger.Log(level, "HTTP {Method} {Path} -> {StatusCode} ({ElapsedMs} ms) user={User} traceId={TraceId}",
                context.Request.Method,
                context.Request.Path,
                status,
                stopwatch.ElapsedMilliseconds,
                user,
                Activity.Current?.Id ?? context.TraceIdentifier);
        }
    }
}
