using Xunit;
using CustomerApi.Models;
using CustomerApi.Services;

namespace CustomerApi.Tests;

public sealed class AccountStatusServiceTests
{
    [Fact]
    public async Task Active_account_can_create_a_service_request()
    {
        var service = new AccountStatusService(new FakeBillingClient(BillingLookupResult.Success(
            new BillingAccount("CUST-1001", "Active", 0m, 5000m, DateTimeOffset.UtcNow))));

        var result = await service.GetAccountStatusAsync("CUST-1001", "test-correlation-id", CancellationToken.None);

        Assert.Equal(AccountStatusOutcome.Success, result.Outcome);
        Assert.True(result.Response!.CanCreateServiceRequest);
        Assert.Equal("test-correlation-id", result.Response.CorrelationId);
    }

    [Fact]
    public async Task Missing_account_maps_to_not_found()
    {
        var service = new AccountStatusService(new FakeBillingClient(BillingLookupResult.Failure(
            new BillingLookupError("CUSTOMER_NOT_FOUND", "No Billing account was found for this customer.", 404, false))));

        var result = await service.GetAccountStatusAsync("CUST-404", "test-correlation-id", CancellationToken.None);

        Assert.Equal(AccountStatusOutcome.NotFound, result.Outcome);
        Assert.Null(result.Response);
    }

    [Fact]
    public async Task Billing_timeout_maps_to_safe_unavailable_outcome()
    {
        var service = new AccountStatusService(new FakeBillingClient(BillingLookupResult.Failure(
            new BillingLookupError("BILLING_TIMEOUT", "Billing did not respond within 3 seconds.", null, true))));

        var result = await service.GetAccountStatusAsync("CUST-TIMEOUT", "test-correlation-id", CancellationToken.None);

        Assert.Equal(AccountStatusOutcome.Unavailable, result.Outcome);
        Assert.Null(result.Response);
    }

    private sealed class FakeBillingClient(BillingLookupResult response) : IBillingClient
    {
        public Task<BillingLookupResult> GetAccountAsync(string customerId, string correlationId, CancellationToken cancellationToken) =>
            Task.FromResult(response);
    }
}
