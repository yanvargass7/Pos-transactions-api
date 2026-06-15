using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;
using Polly;
using PosTransactions.Application.Interfaces;
using System.Threading.RateLimiting;

namespace PosTransactions.Infrastructure.ExternalServices
{
    public class ExternalCallExecutor : IExternalCallExecutor
    {
        private readonly ResiliencePipeline _pipeline;

        public ExternalCallExecutor()
        {
            _pipeline = new ResiliencePipelineBuilder()
                .AddConcurrencyLimiter(new ConcurrencyLimiterOptions
                {
                    PermitLimit = 50,
                    QueueLimit = 100,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                })
                .AddRetry(new RetryStrategyOptions
                {
                    MaxRetryAttempts = 3,
                    Delay = TimeSpan.FromMilliseconds(200),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    ShouldHandle = new PredicateBuilder()
                        .Handle<TimeoutRejectedException>() 
                        .Handle<HttpRequestException>()
                })
                .AddCircuitBreaker(new CircuitBreakerStrategyOptions
                {
                    FailureRatio = 0.5,
                    SamplingDuration = TimeSpan.FromSeconds(30),
                    MinimumThroughput = 20,
                    BreakDuration = TimeSpan.FromSeconds(30),
                    ShouldHandle = new PredicateBuilder()
                        .Handle<TimeoutRejectedException>()
                        .Handle<HttpRequestException>()
                })
                .AddTimeout(TimeSpan.FromSeconds(3))
                .Build();
        }

        public Task<T> ExecuteAsync<T>(
            Func<CancellationToken, Task<T>> operation,
            CancellationToken cancellationToken)
        {
            return _pipeline.ExecuteAsync(
                async token => await operation(token),
                cancellationToken).AsTask();
        }

    }
}