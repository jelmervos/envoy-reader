using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

internal class HealthcheckWriter : IHealthcheckWriter
{
    private readonly IOptions<HealthcheckSettings> settings;
    private readonly ILogger logger;
    private readonly IClock clock;
    private readonly IFileSystem fileSystem;

    public HealthcheckWriter(IOptions<HealthcheckSettings> settings, ILogger<HealthcheckWriter> logger, IClock clock,
        IFileSystem fileSystem)
    {
        this.settings = settings;
        this.logger = logger;
        this.clock = clock;
        this.fileSystem = fileSystem;
    }

    public async Task Healthy()
    {
        var file = settings.Value.HealthCheckFile;
        if (string.IsNullOrWhiteSpace(file))
        {
            return;
        }

        try
        {
            await fileSystem.WriteAllTextAsync(file, clock.Now.ToString("o"));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Exception occurred while writing health check file");
        }
    }

    public void Unhealthy()
    {
        logger.LogWarning("Unhealthy!");

        var file = settings.Value.HealthCheckFile;
        if (string.IsNullOrWhiteSpace(file))
        {
            return;
        }

        try
        {
            fileSystem.DeleteFile(file);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Exception occurred while deleting health check file");
        }
    }
}
