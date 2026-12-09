using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

internal class EnvoyReaderService : BackgroundService
{
    private readonly ILogger<EnvoyReaderService> logger;
    private readonly IOptions<ServiceSettings> serviceSettings;
    private readonly IAggregator aggregator;
    private readonly IHealthcheckWriter healthcheckWriter;
    private readonly IClock clock;

    public EnvoyReaderService(ILogger<EnvoyReaderService> logger, IOptions<ServiceSettings> serviceSettings, IAggregator aggregator,
        IHealthcheckWriter healthcheckWriter, IClock clock)
    {
        this.logger = logger;
        this.serviceSettings = serviceSettings;
        this.aggregator = aggregator;
        this.healthcheckWriter = healthcheckWriter;
        this.clock = clock;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await healthcheckWriter.Healthy();

        var defaultDelay = TimeSpan.FromMinutes(Math.Max(serviceSettings.Value.AggregatorIntervalInMinutes, 2));

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var result = await RunAggregatorSafely(stoppingToken);
                var now = clock.Now;
                var nextCheck = result?.NextCheck;
                var delay = defaultDelay;
                if (nextCheck != null && nextCheck.Value > now)
                {
                    delay = nextCheck.Value - now;
                    if (delay < defaultDelay)
                        delay = defaultDelay;
                }
                logger.LogInformation("Wait {delay} for next aggregator run: {next}", delay, now + delay);
                await clock.Delay(delay, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Ignore cancellation
        }
    }

    private async Task<AggregateResult?> RunAggregatorSafely(CancellationToken stoppingToken)
    {
        try
        {
            var result = await aggregator.Aggregate(stoppingToken);
            await healthcheckWriter.Healthy();
            return result;
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Aggregator exception");
            healthcheckWriter.Unhealthy();
        }
        return null;
    }
}