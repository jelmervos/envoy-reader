using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

internal class HealthcheckService : BackgroundService
{
    private readonly IHostApplicationLifetime lifetime;
    private readonly ILogger<HealthcheckService> logger;
    private readonly IOptions<HealthcheckSettings> settings;
    private readonly IClock clock;
    private readonly ISunriseSunset sunriseSunset;
    private readonly IFileSystem fileSystem;

    public HealthcheckService(IHostApplicationLifetime lifetime, ILogger<HealthcheckService> logger, IOptions<HealthcheckSettings> settings,
        IClock clock, ISunriseSunset sunriseSunset, IFileSystem fileSystem)
    {
        this.lifetime = lifetime;
        this.logger = logger;
        this.settings = settings;
        this.clock = clock;
        this.sunriseSunset = sunriseSunset;
        this.fileSystem = fileSystem;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var isSuccess = await IsHealthy();
            logger.LogInformation("Health check result: {IsSuccess}", isSuccess);
            Environment.ExitCode = isSuccess ? 0 : 1;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Health check");
            Environment.ExitCode = 1;
        }
        finally
        {
            lifetime.StopApplication();
        }
    }

    internal async Task<bool> IsHealthy()
    {
        var healthCheckFile = settings.Value.HealthCheckFile;
        if (string.IsNullOrWhiteSpace(healthCheckFile))
        {
            logger.LogInformation("No health check needed: health check file is not configured");
            return true;
        }

        var isDark = sunriseSunset.Usable && !sunriseSunset.IsThereLightOutside();

        if (!fileSystem.FileExists(healthCheckFile))
        {
            if (isDark)
            {
                logger.LogInformation("Healthy: it is dark outside and no health check file exists");
                return true;
            }

            logger.LogInformation("Unhealthy: health check file does not exist");
            return false;
        }

        logger.LogInformation("Checking health check file: {HealthCheckFile}", healthCheckFile);
        var lastWriteTimeUtc = fileSystem.LastWriteTimeUtc(healthCheckFile);

        if (isDark)
        {
            sunriseSunset.GetPreviousLightPeriod(out var previousLightPeriodStart, out var previousLightPeriodEnd);
            var margin = TimeSpan.FromMinutes(6);

            if (lastWriteTimeUtc < previousLightPeriodStart.Subtract(margin)
                || lastWriteTimeUtc > previousLightPeriodEnd.Add(margin))
            {
                logger.LogInformation("Unhealthy: health check file was not updated during the previous light period: {LastWriteTimeUtc}", lastWriteTimeUtc);
                return false;
            }

            logger.LogInformation("Healthy: health check file was updated during the previous light period");
            return true;
        }

        var threshold = clock.UtcNow.AddMinutes(-6);
        if (lastWriteTimeUtc < threshold)
        {
            logger.LogInformation("Unhealthy: health check file is outdated: {LastWriteTimeUtc}", lastWriteTimeUtc);
            return false;
        }

        logger.LogInformation("Healthy!");
        return true;
    }
}