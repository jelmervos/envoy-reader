using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

internal class SunriseSunset : ISunriseSunset
{
    private readonly ILogger<SunriseSunset> logger;
    private readonly IClock clock;
    private readonly SystemLocationSettings location;

    public SunriseSunset(ILogger<SunriseSunset> logger, IClock clock, IOptions<SystemLocationSettings> location)
    {
        this.logger = logger;
        this.clock = clock;
        this.location = location.Value;
    }

    public bool IsThereLightOutside(out DateTimeOffset nextSunrise)
    {
        if (!Usable)
        {
            throw new InvalidOperationException($"{nameof(SunriseSunset)} is unusable");
        }

        var now = clock.Now;
        GetLightPeriod(now.Date, out var sunrise, out var sunset);

        logger.LogInformation("Lat: {Latitude}, Long: {Longitude}, Now: {Now}, Rise: {Sunrise}, Set: {Sunset}",
            location.Latitude, location.Longitude, now, sunrise, sunset);

        var nextSunriseDate = now >= sunrise
            ? now.Date.AddDays(1)
            : now.Date;

        Sunriset.CivilTwilight(
            nextSunriseDate.Year,
            nextSunriseDate.Month,
            nextSunriseDate.Day,
            location.Latitude!.Value,
            location.Longitude!.Value,
            out double nextTsunrise,
            out _);

        nextSunrise = new DateTimeOffset(
            DateOnly.FromDateTime(nextSunriseDate),
            TimeOnly.FromTimeSpan(TimeSpan.FromHours(nextTsunrise)),
            TimeSpan.Zero).ToLocalTime();

        if ((now > sunrise) && (now < sunset))
        {
            return true;
        }

        return false;
    }

    public void GetPreviousLightPeriod(out DateTimeOffset start, out DateTimeOffset end)
    {
        if (!Usable)
        {
            throw new InvalidOperationException($"{nameof(SunriseSunset)} is unusable");
        }

        var now = clock.Now;
        GetLightPeriod(now.Date, out _, out var sunset);
        var previousLightPeriodDate = now >= sunset ? now.Date : now.Date.AddDays(-1);
        GetLightPeriod(previousLightPeriodDate, out start, out end);
    }

    private void GetLightPeriod(DateTime date, out DateTimeOffset sunrise, out DateTimeOffset sunset)
    {
        Sunriset.CivilTwilight(date.Year, date.Month, date.Day, location.Latitude!.Value, location.Longitude!.Value,
            out double tsunrise, out double tsunset);

        sunrise = new DateTimeOffset(DateOnly.FromDateTime(date), TimeOnly.FromTimeSpan(TimeSpan.FromHours(tsunrise)), TimeSpan.Zero).ToLocalTime();
        sunset = new DateTimeOffset(DateOnly.FromDateTime(date), TimeOnly.FromTimeSpan(TimeSpan.FromHours(tsunset)), TimeSpan.Zero).ToLocalTime();
    }

    public bool IsThereLightOutside() => IsThereLightOutside(out _);

    public bool Usable => location.Latitude is >= -90 and <= 90
        && location.Longitude is >= -180 and <= 180;
}
