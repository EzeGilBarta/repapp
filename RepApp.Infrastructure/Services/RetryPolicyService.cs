using Microsoft.Extensions.Logging;
using Npgsql;

namespace RepApp.Infrastructure.Services;

/// <summary>
/// Service for implementing retry logic with exponential backoff for transient failures
/// </summary>
public class RetryPolicyService
{
    private readonly ILogger<RetryPolicyService> _logger;
    private const int MaxRetryAttempts = 3;
    private static readonly TimeSpan[] RetryDelays = new[]
    {
        TimeSpan.FromMilliseconds(100),
        TimeSpan.FromMilliseconds(200),
        TimeSpan.FromMilliseconds(400)
    };
    private static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(5);

    public RetryPolicyService(ILogger<RetryPolicyService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Execute an operation with retry logic for transient failures
    /// </summary>
    public async Task<T> ExecuteWithRetryAsync<T>(
        Func<Task<T>> operation,
        string operationName)
    {
        int attempt = 0;
        Exception? lastException = null;

        while (attempt < MaxRetryAttempts)
        {
            try
            {
                return await operation();
            }
            catch (Exception ex) when (IsTransientException(ex))
            {
                attempt++;
                lastException = ex;

                if (attempt >= MaxRetryAttempts)
                {
                    _logger.LogError(
                        ex,
                        "Operation '{OperationName}' failed after {MaxAttempts} attempts",
                        operationName,
                        MaxRetryAttempts
                    );
                    throw;
                }

                var delay = GetRetryDelay(attempt);
                _logger.LogWarning(
                    ex,
                    "Transient failure on operation '{OperationName}' (attempt {Attempt}/{MaxAttempts}). Retrying in {Delay}ms...",
                    operationName,
                    attempt,
                    MaxRetryAttempts,
                    delay.TotalMilliseconds
                );

                await Task.Delay(delay);
            }
        }

        // This should never be reached, but just in case
        throw lastException ?? new InvalidOperationException("Retry logic failed unexpectedly");
    }

    /// <summary>
    /// Execute an operation with retry logic for transient failures (void return)
    /// </summary>
    public async Task ExecuteWithRetryAsync(
        Func<Task> operation,
        string operationName)
    {
        await ExecuteWithRetryAsync(async () =>
        {
            await operation();
            return true; // Dummy return value
        }, operationName);
    }

    /// <summary>
    /// Determine if an exception is transient and should be retried
    /// </summary>
    private bool IsTransientException(Exception ex)
    {
        // PostgreSQL transient errors
        if (ex is NpgsqlException npgsqlEx)
        {
            // Connection errors, timeout errors, etc.
            return npgsqlEx.IsTransient ||
                   npgsqlEx.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase) ||
                   npgsqlEx.Message.Contains("connection", StringComparison.OrdinalIgnoreCase) ||
                   npgsqlEx.Message.Contains("network", StringComparison.OrdinalIgnoreCase);
        }

        // Timeout exceptions
        if (ex is TimeoutException)
        {
            return true;
        }

        // IO exceptions (network issues)
        if (ex is System.IO.IOException)
        {
            return true;
        }

        // Check inner exception
        if (ex.InnerException != null)
        {
            return IsTransientException(ex.InnerException);
        }

        return false;
    }

    /// <summary>
    /// Get the retry delay for a given attempt using exponential backoff
    /// </summary>
    private TimeSpan GetRetryDelay(int attempt)
    {
        if (attempt <= 0 || attempt > RetryDelays.Length)
        {
            return MaxDelay;
        }

        var delay = RetryDelays[attempt - 1];
        return delay > MaxDelay ? MaxDelay : delay;
    }
}
