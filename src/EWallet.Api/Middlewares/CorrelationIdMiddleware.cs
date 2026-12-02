using System.Diagnostics;

namespace EWallet.Api.Middlewares;

public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    private const string CorrelationHeader = "X-Correlation-ID";
    private const string TraceHeader = "X-Trace-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = GetCorrelationId(context);

        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;

        context.Response.Headers[CorrelationHeader] = correlationId;
        context.Response.Headers[TraceHeader] = traceId;

        using var scope = logger.BeginScope(
            "CorrelationId: {CorrelationId}, TraceId: {TraceId}", correlationId, traceId
        );

        await next(context);
    }

    private static string GetCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(CorrelationHeader, out var headerValue))
        {
            var value = headerValue.ToString();

            if (IsValidCorrelationId(value)) return value;
        }

        return Guid.NewGuid().ToString("N");
    }

    private static bool IsValidCorrelationId(string value)
    {
        return value.Length is > 0 and <= 128 && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or ':');
    }
}
