using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Serilog;
using Serilog.Context;
using Serilog.Events;

namespace Common.Logging;

public static class RequestLoggingExtensions
{
    public const string CorrelationHeaderName = "X-Correlation-ID";

    public static IApplicationBuilder UseLandscapeRequestLogging(this IApplicationBuilder app)
    {
        app.Use(async (context, next) =>
        {
            var suppliedCorrelationId = context.Request.Headers[CorrelationHeaderName].FirstOrDefault();
            var correlationId = NormalizeCorrelationId(suppliedCorrelationId) ?? context.TraceIdentifier;

            context.TraceIdentifier = correlationId;
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[CorrelationHeaderName] = correlationId;
                return Task.CompletedTask;
            });

            using (LogContext.PushProperty("CorrelationId", correlationId))
            using (LogContext.PushProperty("RequestUser", context.User.Identity?.Name ?? "anonymous"))
            {
                await next();
            }
        });

        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate =
                "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms " +
                "(CorrelationId: {CorrelationId})";
            options.GetLevel = (httpContext, elapsed, exception) =>
            {
                if (exception is not null || httpContext.Response.StatusCode >= 500)
                    return LogEventLevel.Error;
                if (httpContext.Response.StatusCode >= 400)
                    return LogEventLevel.Warning;
                return LogEventLevel.Information;
            };
            options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            {
                diagnosticContext.Set("CorrelationId", httpContext.TraceIdentifier);
                diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
                diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
                diagnosticContext.Set("RequestUser", httpContext.User.Identity?.Name ?? "anonymous");
            };
        });

        return app;
    }

    private static string? NormalizeCorrelationId(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var trimmed = value.Trim();
        if (trimmed.Length > 128) return null;
        return trimmed.All(character => char.IsLetterOrDigit(character) || character is '-' or '_' or '.' or ':')
            ? trimmed
            : null;
    }
}
