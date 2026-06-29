namespace BillingApi.Models;

public sealed record BillingAccount(
    string CustomerId,
    string Status,
    decimal Balance,
    decimal AvailableCredit,
    DateTimeOffset LastUpdatedUtc);
