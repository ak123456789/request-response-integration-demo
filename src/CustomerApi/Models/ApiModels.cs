namespace CustomerApi.Models;

public sealed record BillingOptions
{
    public string BaseUrl { get; init; } = "http://localhost:8081";
    public int TimeoutSeconds { get; init; } = 3;
    public int MaxRetryAttempts { get; init; } = 2;
    public int CircuitBreakerFailureThreshold { get; init; } = 3;
    public int CircuitBreakerOpenSeconds { get; init; } = 30;
}

public sealed record SecurityOptions
{
    public bool RequireApiKey { get; init; }
    public string ApiKey { get; init; } = "local-demo-key";
}

public sealed record BillingAccount(
    string CustomerId,
    string Status,
    decimal Balance,
    decimal AvailableCredit,
    DateTimeOffset LastUpdatedUtc);

public sealed record AccountStatusResponse(
    string CustomerId,
    string AccountStatus,
    decimal Balance,
    decimal AvailableCredit,
    bool CanCreateServiceRequest,
    string CorrelationId,
    DateTimeOffset CheckedAtUtc);

public sealed record CreateServiceRequestRequest(
    string CustomerId,
    string ServiceType,
    string Description);

public sealed record CreateServiceRequestResponse(
    string ServiceRequestId,
    string CustomerId,
    string ServiceType,
    string Status,
    string CorrelationId,
    DateTimeOffset CreatedAtUtc);

public sealed record BillingLookupError(
    string Code,
    string Message,
    int? DownstreamStatusCode,
    bool IsTransient);

public sealed record BillingLookupResult(
    BillingAccount? Account,
    BillingLookupError? Error)
{
    public bool IsSuccess => Account is not null;

    public static BillingLookupResult Success(BillingAccount account) => new(account, null);
    public static BillingLookupResult Failure(BillingLookupError error) => new(null, error);
}

public enum AccountStatusOutcome
{
    Success,
    NotFound,
    Unavailable
}

public sealed record AccountStatusResult(
    AccountStatusOutcome Outcome,
    AccountStatusResponse? Response,
    BillingLookupError? Error);
