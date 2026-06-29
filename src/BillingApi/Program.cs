using Microsoft.AspNetCore.Http;
using BillingApi.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();

var accounts = new Dictionary<string, BillingAccount>(StringComparer.OrdinalIgnoreCase)
{
    ["CUST-1001"] = new("CUST-1001", "Active", 0m, 5000m, DateTimeOffset.UtcNow),
    ["CUST-1002"] = new("CUST-1002", "Suspended", 1250.75m, 0m, DateTimeOffset.UtcNow),
    ["CUST-1003"] = new("CUST-1003", "Past Due", 438.20m, 0m, DateTimeOffset.UtcNow)
};

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Billing API" }));

app.MapGet("/api/billing/accounts/{customerId}", async (string customerId, HttpContext context, CancellationToken cancellationToken) =>
{
    var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
    context.Response.Headers["X-Correlation-ID"] = correlationId;

    if (customerId.Equals("CUST-TIMEOUT", StringComparison.OrdinalIgnoreCase))
    {
        await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
    }

    if (customerId.Equals("CUST-ERROR", StringComparison.OrdinalIgnoreCase))
    {
        return Results.Problem(
            title: "Billing system error",
            detail: "The Billing system intentionally returned a transient error for this demo.",
            statusCode: StatusCodes.Status500InternalServerError,
            extensions: new Dictionary<string, object?> { ["correlationId"] = correlationId });
    }

    if (!accounts.TryGetValue(customerId, out var account))
    {
        return Results.Problem(
            title: "Customer not found",
            detail: $"No Billing account exists for '{customerId}'.",
            statusCode: StatusCodes.Status404NotFound,
            extensions: new Dictionary<string, object?> { ["correlationId"] = correlationId });
    }

    return Results.Ok(account);
});

app.Run();

public partial class Program;
