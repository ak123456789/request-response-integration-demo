using CustomerApi.Models;

namespace CustomerApi.Services;

public sealed class AccountStatusService(IBillingClient billingClient)
{
    public async Task<AccountStatusResult> GetAccountStatusAsync(
        string customerId,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var lookup = await billingClient.GetAccountAsync(customerId, correlationId, cancellationToken);
        if (lookup.IsSuccess && lookup.Account is { } account)
        {
            var normalizedStatus = account.Status.Trim();
            return new AccountStatusResult(
                AccountStatusOutcome.Success,
                new AccountStatusResponse(
                    account.CustomerId,
                    normalizedStatus,
                    account.Balance,
                    account.AvailableCredit,
                    string.Equals(normalizedStatus, "Active", StringComparison.OrdinalIgnoreCase),
                    correlationId,
                    DateTimeOffset.UtcNow),
                null);
        }

        if (lookup.Error?.Code == "CUSTOMER_NOT_FOUND")
        {
            return new AccountStatusResult(AccountStatusOutcome.NotFound, null, lookup.Error);
        }

        return new AccountStatusResult(AccountStatusOutcome.Unavailable, null, lookup.Error);
    }
}
