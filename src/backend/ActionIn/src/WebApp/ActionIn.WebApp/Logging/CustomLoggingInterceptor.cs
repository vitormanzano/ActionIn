using Microsoft.AspNetCore.HttpLogging;

namespace ActionIn.WebApp.Logging;

public class CustomLoggingInterceptor : IHttpLoggingInterceptor
{
    public ValueTask OnRequestAsync(HttpLoggingInterceptorContext context)
    {
        // Example: Remove specific headers from being logged
        context.HttpContext.Request.Headers.Remove("X-API-Key");
        var traceId = context.HttpContext.Request.Headers.TryGetValue("trace-id", out var values) ? values.FirstOrDefault() : null;
        traceId ??= Guid.NewGuid().ToString();

        // Example: Add custom information to log
        context.AddParameter("traceId", traceId);
        context.AddParameter("RequestId", Guid.NewGuid().ToString());

        return ValueTask.CompletedTask;
    }

    public ValueTask OnResponseAsync(HttpLoggingInterceptorContext context)
    {
        // Example: Remove sensitive response header
        context.HttpContext.Response.Headers.Remove("Set-Cookie");

        // Example: Log additional context
        context.AddParameter("new-response-field", Guid.NewGuid().ToString());

        return ValueTask.CompletedTask;
    }
}

