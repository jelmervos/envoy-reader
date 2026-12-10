using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Refit;
using System.Text.Json;

[OptionsValidator]
internal partial class ValidateHomeAssistantSettings : IValidateOptions<HomeAssistantSettings>
{
}

internal static class HomeAssistantServiceExtensions
{
    public static IServiceCollection AddHomeAssistantOptions(this IServiceCollection services)
    {
        services.AddOptions<HomeAssistantSettings>()
                .BindConfiguration(ConfigSections.HomeAssistant)
                .Validate(settings =>
                    Uri.TryCreate(settings.Address, UriKind.Absolute, out var address)
                    && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps),
                    "HomeAssistant:Address must be an absolute HTTP or HTTPS URL.")
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<HomeAssistantSettings>, ValidateHomeAssistantSettings>();

        return services;
    }

    public static IServiceCollection AddHomeAssistantApi(this IServiceCollection services)
    {
        services.AddRefitGeneratedClient<IHomeAssistantApi>(provider =>
        {
            var homeAssistantSettings = provider.GetRequiredService<IOptions<HomeAssistantSettings>>();
            return new RefitSettings
            {
                ContentSerializer = GetContentSerializer(),
                AuthorizationHeaderValueGetter = (request, cancelToken) => ValueTask.FromResult(homeAssistantSettings.Value.Token)
            };
        }).ConfigureHttpClient((provider, client) =>
        {
            var homeAssistantSettings = provider.GetRequiredService<IOptions<HomeAssistantSettings>>();
            client.BaseAddress = new Uri(homeAssistantSettings.Value.Address);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        return services;
    }

    private static SystemTextJsonContentSerializer GetContentSerializer() =>
        new(new JsonSerializerOptions
        {
            TypeInfoResolver = HomeAssistantSerializerContext.Default
        });
}