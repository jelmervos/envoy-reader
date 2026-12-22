internal interface ISunriseSunset
{
    bool IsThereLightOutside();
    bool IsThereLightOutside(out DateTimeOffset nextSunrise);
    void GetPreviousLightPeriod(out DateTimeOffset start, out DateTimeOffset end);
    bool Usable { get; }
}