using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

[OptionsValidator]
internal partial class ValidateSystemLocationSettings : IValidateOptions<SystemLocationSettings>
{
}

internal static class SunriseSunsetServiceExtensions
{
    public static IServiceCollection AddSunriseSunsetOptions(this IServiceCollection services)
    {
        services.AddOptions<SystemLocationSettings>()
                .BindConfiguration(ConfigSections.SystemLocation)
                .Validate(settings => settings.Latitude.HasValue == settings.Longitude.HasValue,
                    "SystemLocation latitude and longitude must be configured together.")
                .ValidateOnStart();
        services.AddSingleton<IValidateOptions<SystemLocationSettings>, ValidateSystemLocationSettings>();

        return services;
    }
}
