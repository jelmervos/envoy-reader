using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NEnvoy;
using NEnvoy.Models;
using System.Net;

internal class EnvoyClientFactory : IEnvoyClientFactory
{
    private static readonly EnvoyClientOptions clientOptions = new()
    {
        ConfigureHttpClient = httpClient => httpClient.Timeout = TimeSpan.FromSeconds(60)
    };

    private readonly ILogger<EnvoyClientFactory> logger;
    private readonly IOptions<EnvoyClientSettings> settings;

    public EnvoyClientFactory(ILogger<EnvoyClientFactory> logger, IOptions<EnvoyClientSettings> settings)
    {
        this.logger = logger;
        this.settings = settings;
    }

    public async Task<IEnvoyClient> Create(CancellationToken cancellationToken = default)
    {
        EnvoyClient client;
        var connectionInfo = new EnvoyConnectionInfo()
        {
            EnvoyHost = settings.Value.Host,
            Username = settings.Value.Username,
            Password = settings.Value.Password
        };

        var tokenFile = Utilities.FullPath(settings.Value.TokenFile);

        logger.LogInformation("Create client for {Host}, token file: {TokenFile}", connectionInfo.EnvoyHost, tokenFile);

        if (File.Exists(tokenFile))
        {
            logger.LogInformation("Use token from file");
            var token = await File.ReadAllTextAsync(tokenFile, cancellationToken).ConfigureAwait(false);
            client = EnvoyClient.FromToken(token, connectionInfo, clientOptions);
            try
            {
                var info = await client.GetHomeAsync(cancellationToken).ConfigureAwait(false);
                return client;
            }
            catch (Refit.ApiRequestException ex) when (ex.InnerException is HttpRequestException httpRequestException)
            {
                if (httpRequestException?.StatusCode == HttpStatusCode.Unauthorized)
                    logger.LogInformation("Unauthorized, try getting new token");
                else
                    throw;
            }
        }

        logger.LogInformation("Use login");
        client = await EnvoyClient.FromLoginAsync(connectionInfo, clientOptions, cancellationToken).ConfigureAwait(false);
        var tokenFileDirectory = Path.GetDirectoryName(tokenFile);
        if (!string.IsNullOrEmpty(tokenFileDirectory))
        {
            logger.LogInformation("Create directory {TokenFileDirectory}", tokenFileDirectory);
            Directory.CreateDirectory(tokenFileDirectory);
        }
        await File.WriteAllTextAsync(tokenFile, client.GetToken(), cancellationToken).ConfigureAwait(false);
        return client;
    }
}
