using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using CustomerApi.Middleware;
using CustomerApi.Models;
using CustomerApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<BillingOptions>(builder.Configuration.GetSection("Billing"));
builder.Services.Configure<SecurityOptions>(builder.Configuration.GetSection("Security"));
builder.Services.AddProblemDetails();
builder.Services.AddCors(options => options.AddPolicy("angular-client", policy =>
    policy.WithOrigins("http://localhost:4200", "http://localhost:4201")
        .AllowAnyHeader()
        .AllowAnyMethod()));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("public-api", limiterOptions =>
    {
        limiterOptions.PermitLimit = 60;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueLimit = 0;
        limiterOptions.AutoReplenishment = true;
    });
});

builder.Services.AddSingleton<IBillingCircuitBreaker, BillingCircuitBreaker>();
builder.Services.AddHttpClient<IBillingClient, BillingHttpClient>((serviceProvider, client) =>
{
    var billingOptions = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<BillingOptions>>().Value;
    client.BaseAddress = new Uri(billingOptions.BaseUrl.TrimEnd('/'));
    client.Timeout = TimeSpan.FromSeconds(billingOptions.TimeoutSeconds);
});
builder.Services.AddScoped<AccountStatusService>();
builder.Services.AddScoped<ServiceRequestService>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseCors("angular-client");
app.UseMiddleware<ApiKeyMiddleware>();
app.UseRateLimiter();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Customer API" }));
app.MapGet("/", () => Results.Ok(new
{
    service = "Customer API",
    documentation = "/api/v1/customers/{customerId}/account-status"
}));

var v1 = app.MapGroup("/api/v1").RequireRateLimiting("public-api");

v1.MapGet("/customers/{customerId}/account-status", async (
    string customerId,
    HttpContext context,
    AccountStatusService accountStatusService,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(customerId) || customerId.Length > 64)
    {
        return Results.Problem(
            title: "Invalid customer ID",
            detail: "customerId must contain between 1 and 64 characters.",
            statusCode: StatusCodes.Status400BadRequest,
            extensions: CorrelationExtension(context));
    }

    var result = await accountStatusService.GetAccountStatusAsync(customerId, GetCorrelationId(context), cancellationToken);
    return ToHttpResult(result, context);
});

v1.MapPost("/service-requests", async (
    CreateServiceRequestRequest request,
    HttpContext context,
    ServiceRequestService serviceRequestService,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.CustomerId) || string.IsNullOrWhiteSpace(request.ServiceType) || string.IsNullOrWhiteSpace(request.Description))
    {
        return Results.Problem(
            title: "Validation failed",
            detail: "customerId, serviceType, and description are required.",
            statusCode: StatusCodes.Status400BadRequest,
            extensions: CorrelationExtension(context));
    }

    if (request.CustomerId.Length > 64 || request.ServiceType.Length > 100 || request.Description.Length > 1000)
    {
        return Results.Problem(
            title: "Validation failed",
            detail: "One or more fields exceed the permitted length.",
            statusCode: StatusCodes.Status400BadRequest,
            extensions: CorrelationExtension(context));
    }

    var (response, failure) = await serviceRequestService.CreateAsync(request, GetCorrelationId(context), cancellationToken);
    if (response is not null)
    {
        return Results.Created($"/api/v1/service-requests/{response.ServiceRequestId}", response);
    }

    if (failure is { Outcome: AccountStatusOutcome.Success, Error: not null })
    {
        return Results.Problem(
            title: "Service request blocked",
            detail: failure.Error.Message,
            statusCode: StatusCodes.Status409Conflict,
            extensions: CorrelationExtension(context));
    }

    return ToHttpResult(failure!, context);
});

app.Run();

static IResult ToHttpResult(AccountStatusResult result, HttpContext context) => result.Outcome switch
{
    AccountStatusOutcome.Success => Results.Ok(result.Response),
    AccountStatusOutcome.NotFound => Results.Problem(
        title: "Customer not found",
        detail: result.Error?.Message,
        statusCode: StatusCodes.Status404NotFound,
        extensions: CorrelationExtension(context)),
    _ => Results.Problem(
        title: "Billing system unavailable",
        detail: result.Error?.Message ?? "Billing could not process the request.",
        statusCode: StatusCodes.Status503ServiceUnavailable,
        extensions: CorrelationExtension(context))
};

static string GetCorrelationId(HttpContext context) =>
    context.Items[CorrelationIdMiddleware.HeaderName]?.ToString() ?? Guid.NewGuid().ToString("N");

static Dictionary<string, object?> CorrelationExtension(HttpContext context) => new()
{
    ["correlationId"] = GetCorrelationId(context)
};

public partial class Program;
