using Microsoft.AspNetCore.Http;
using CustomerApi.Models;

namespace CustomerApi.Services;

public sealed class ServiceRequestService(AccountStatusService accountStatusService)
{
    public async Task<(CreateServiceRequestResponse? Response, AccountStatusResult? Failure)> CreateAsync(
        CreateServiceRequestRequest request,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var accountResult = await accountStatusService.GetAccountStatusAsync(request.CustomerId, correlationId, cancellationToken);
        if (accountResult.Outcome != AccountStatusOutcome.Success)
        {
            return (null, accountResult);
        }

        if (!accountResult.Response!.CanCreateServiceRequest)
        {
            return (null, new AccountStatusResult(
                AccountStatusOutcome.Success,
                accountResult.Response,
                new BillingLookupError(
                    "ACCOUNT_NOT_ACTIVE",
                    $"A service request cannot be created while the account status is '{accountResult.Response.AccountStatus}'.",
                    StatusCodes.Status409Conflict,
                    false)));
        }

        // A real implementation would persist this through a transactional work-order service.
        var response = new CreateServiceRequestResponse(
            $"SR-{Guid.NewGuid():N}"[..15].ToUpperInvariant(),
            request.CustomerId,
            request.ServiceType.Trim(),
            "Created",
            correlationId,
            DateTimeOffset.UtcNow);

        return (response, null);
    }
}
