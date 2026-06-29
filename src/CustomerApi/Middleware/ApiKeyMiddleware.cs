using Microsoft.AspNetCore.Http;
using CustomerApi.Models;
using Microsoft.Extensions.Options;

namespace CustomerApi.Middleware;

public sealed class ApiKeyMiddleware(RequestDelegate next, IOptions<SecurityOptions> securityOptions)
{
    private const string ApiKeyHeaderName = "X-API-Key";

    public async Task InvokeAsync(HttpContext context)
    {
        var security = securityOptions.Value;
        if (!security.RequireApiKey || context.Request.Path.StartsWithSegments("/health"))
        {
            await next(context);
            return;
        }

        var suppliedApiKey = context.Request.Headers[ApiKeyHeaderName].FirstOrDefault();
        if (!string.Equals(suppliedApiKey, security.ApiKey, StringComparison.Ordinal))
        {
            await Results.Problem(
                title: "Unauthorized",
                detail: $"A valid {ApiKeyHeaderName} header is required.",
                statusCode: StatusCodes.Status401Unauthorized,
                extensions: new Dictionary<string, object?>
                {
                    ["correlationId"] = context.Items[CorrelationIdMiddleware.HeaderName]?.ToString()
                }).ExecuteAsync(context);
            return;
        }

        await next(context);
    }
}
