using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace UnitTests;

public class HealthcheckServiceTests
{
    private static readonly DateTimeOffset now = new(2026, 6, 2, 23, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset previousLightPeriodStart = new(2026, 6, 2, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset previousLightPeriodEnd = new(2026, 6, 2, 21, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task IsHealthy_WhenDarkAndFileIsFromPreviousLightPeriod_ReturnsTrue()
    {
        var result = await RunHealthcheck(isUsable: true, isLight: false, lastWriteTimeUtc: previousLightPeriodStart.AddHours(4));

        Assert.True(result);
    }

    [Fact]
    public async Task IsHealthy_WhenDarkAndFileIsAtGraceBoundary_ReturnsTrue()
    {
        var resultBeforeSunrise = await RunHealthcheck(isUsable: true, isLight: false, lastWriteTimeUtc: previousLightPeriodStart.AddMinutes(-6));
        var resultAfterSunset = await RunHealthcheck(isUsable: true, isLight: false, lastWriteTimeUtc: previousLightPeriodEnd.AddMinutes(6));

        Assert.True(resultBeforeSunrise);
        Assert.True(resultAfterSunset);
    }

    [Fact]
    public async Task IsHealthy_WhenDarkAndFileIsBeyondGraceBoundary_ReturnsFalse()
    {
        var resultBeforeSunrise = await RunHealthcheck(isUsable: true, isLight: false, lastWriteTimeUtc: previousLightPeriodStart.AddMinutes(-7));
        var resultAfterSunset = await RunHealthcheck(isUsable: true, isLight: false, lastWriteTimeUtc: previousLightPeriodEnd.AddMinutes(7));

        Assert.False(resultBeforeSunrise);
        Assert.False(resultAfterSunset);
    }

    [Fact]
    public async Task IsHealthy_WhenDarkAndFileIsOutsidePreviousLightPeriod_ReturnsFalse()
    {
        var result = await RunHealthcheck(isUsable: true, isLight: false, lastWriteTimeUtc: previousLightPeriodStart.AddDays(-1).AddHours(4));

        Assert.False(result);
    }

    [Fact]
    public async Task IsHealthy_WhenDarkAndFileDoesNotExist_ReturnsTrue()
    {
        var result = await RunHealthcheck(isUsable: true, isLight: false, lastWriteTimeUtc: null);

        Assert.True(result);
    }

    [Fact]
    public async Task IsHealthy_WhenLightAndFileIsRecent_ReturnsTrue()
    {
        var result = await RunHealthcheck(isUsable: true, isLight: true, lastWriteTimeUtc: now.AddMinutes(-5));

        Assert.True(result);
    }

    [Fact]
    public async Task IsHealthy_WhenLightAndFileIsStale_ReturnsFalse()
    {
        var result = await RunHealthcheck(isUsable: true, isLight: true, lastWriteTimeUtc: now.AddMinutes(-7));

        Assert.False(result);
    }

    [Fact]
    public async Task IsHealthy_WhenLightInformationIsUnavailableAndFileDoesNotExist_ReturnsFalse()
    {
        var result = await RunHealthcheck(isUsable: false, isLight: false, lastWriteTimeUtc: null);

        Assert.False(result);
    }

    private static async Task<bool> RunHealthcheck(bool isUsable, bool isLight, DateTimeOffset? lastWriteTimeUtc)
    {
        const string healthCheckFile = "healthcheck";
        var fileIO = Substitute.For<IFileSystem>();
        fileIO.FileExists(healthCheckFile).Returns(lastWriteTimeUtc.HasValue);
        if (lastWriteTimeUtc.HasValue)
        {
            fileIO.LastWriteTimeUtc(healthCheckFile).Returns(lastWriteTimeUtc.Value);
        }

        var clock = Substitute.For<IClock>();
        clock.Now.Returns(now);
        clock.UtcNow.Returns(now);

        var service = new HealthcheckService(
            Substitute.For<IHostApplicationLifetime>(),
            Substitute.For<ILogger<HealthcheckService>>(),
            Options.Create(new HealthcheckSettings { HealthCheckFile = healthCheckFile }),
            clock,
            new TestSunriseSunset(isUsable, isLight),
            fileIO);

        return await service.IsHealthy();
    }

    private sealed class TestSunriseSunset(bool usable, bool isLight) : ISunriseSunset
    {
        public bool Usable => usable;

        public bool IsThereLightOutside(out DateTimeOffset nextSunrise)
        {
            nextSunrise = now.AddHours(6);
            return isLight;
        }

        public void GetPreviousLightPeriod(out DateTimeOffset start, out DateTimeOffset end)
        {
            start = previousLightPeriodStart;
            end = previousLightPeriodEnd;
        }

        public bool IsThereLightOutside() => IsThereLightOutside(out _);
    }
}
