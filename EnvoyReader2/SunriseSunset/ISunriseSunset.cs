internal interface ISunriseSunset
{
    bool IsThereLightOutside(out DateTimeOffset nextSunrise);
    bool Usable { get; }
}