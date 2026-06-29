using CustomerApi.Models;
using Microsoft.Extensions.Options;

namespace CustomerApi.Services;

public interface IBillingCircuitBreaker
{
    bool TryAcquire(out TimeSpan retryAfter);
    void RecordSuccess();
    void RecordTransientFailure();
}

public sealed class BillingCircuitBreaker(IOptions<BillingOptions> options) : IBillingCircuitBreaker
{
    private readonly object _gate = new();
    private int _consecutiveTransientFailures;
    private DateTimeOffset? _openUntil;

    public bool TryAcquire(out TimeSpan retryAfter)
    {
        lock (_gate)
        {
            if (_openUntil is { } openUntil && openUntil > DateTimeOffset.UtcNow)
            {
                retryAfter = openUntil - DateTimeOffset.UtcNow;
                return false;
            }

            if (_openUntil is not null)
            {
                _openUntil = null;
                _consecutiveTransientFailures = 0;
            }

            retryAfter = TimeSpan.Zero;
            return true;
        }
    }

    public void RecordSuccess()
    {
        lock (_gate)
        {
            _consecutiveTransientFailures = 0;
            _openUntil = null;
        }
    }

    public void RecordTransientFailure()
    {
        lock (_gate)
        {
            _consecutiveTransientFailures++;
            if (_consecutiveTransientFailures >= options.Value.CircuitBreakerFailureThreshold)
            {
                _openUntil = DateTimeOffset.UtcNow.AddSeconds(options.Value.CircuitBreakerOpenSeconds);
            }
        }
    }
}
