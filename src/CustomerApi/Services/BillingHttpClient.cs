using Microsoft.AspNetCore.Http;
using System.Net;
using System.Net.Http.Json;
using CustomerApi.Middleware;
using CustomerApi.Models;
using Microsoft.Extensions.Options;

namespace CustomerApi.Services;

public interface IBillingClient
{
    Task<BillingLookupResult> GetAccountAsync(string customerId, string correlationId, CancellationToken cancellationToken);
}

public sealed class BillingHttpClient(
    HttpClient httpClient,
    IOptions<BillingOptions> options,
    IBillingCircuitBreaker circuitBreaker,
    ILogger<BillingHttpClient> logger) : IBillingClient
{
    public async Task<BillingLookupResult> GetAccountAsync(string customerId, string correlationId, CancellationToken cancellationToken)
    {
        if (!circuitBreaker.TryAcquire(out var retryAfter))
        {
            return BillingLookupResult.Failure(new BillingLookupError(
                "BILLING_CIRCUIT_OPEN",
                $"Billing is temporarily unavailable. Retry after approximately {Math.Ceiling(retryAfter.TotalSeconds)} seconds.",
                StatusCodes.Status503ServiceUnavailable,
                true));
        }

        var maxAttempts = Math.Max(1, options.Value.MaxRetryAttempts);
        BillingLookupError? lastError = null;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/billing/accounts/{Uri.EscapeDataString(customerId)}");
                request.Headers.Add(CorrelationIdMiddleware.HeaderName, correlationId);

                using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    var account = await response.Content.ReadFromJsonAsync<BillingAccount>(cancellationToken: cancellationToken);
                    if (account is null)
                    {
                        circuitBreaker.RecordTransientFailure();
                        return BillingLookupResult.Failure(new BillingLookupError(
                            "BILLING_INVALID_RESPONSE",
                            "Billing returned an empty account response.",
                            (int)response.StatusCode,
                            true));
                    }

                    circuitBreaker.RecordSuccess();
                    return BillingLookupResult.Success(account);
                }

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return BillingLookupResult.Failure(new BillingLookupError(
                        "CUSTOMER_NOT_FOUND",
                        "No Billing account was found for this customer.",
                        (int)response.StatusCode,
                        false));
                }

                lastError = new BillingLookupError(
                    "BILLING_HTTP_ERROR",
                    $"Billing returned HTTP {(int)response.StatusCode}.",
                    (int)response.StatusCode,
                    (int)response.StatusCode >= 500);

                if (!lastError.IsTransient)
                {
                    return BillingLookupResult.Failure(lastError);
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                lastError = new BillingLookupError(
                    "BILLING_TIMEOUT",
                    $"Billing did not respond within {options.Value.TimeoutSeconds} seconds.",
                    null,
                    true);
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning(exception, "Billing request failed for customer {CustomerId} on attempt {Attempt}", customerId, attempt);
                lastError = new BillingLookupError(
                    "BILLING_NETWORK_ERROR",
                    "Billing could not be reached.",
                    null,
                    true);
            }

            if (attempt < maxAttempts)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(150 * attempt), cancellationToken);
            }
        }

        circuitBreaker.RecordTransientFailure();
        return BillingLookupResult.Failure(lastError ?? new BillingLookupError(
            "BILLING_UNKNOWN_ERROR",
            "Billing could not process the request.",
            null,
            true));
    }
}
