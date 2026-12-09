using Microsoft.Extensions.Options;
using NSubstitute;

namespace UnitTests;

public partial class EnvoyReaderServiceTests(ITestOutputHelper output)
{
    [Fact]
    public async Task TestServiceDelay()
    {
        var ct = TestContext.Current.CancellationToken;

        var now = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(now);

        var aggregator = Substitute.For<IAggregator>();
        var aggregateResult = new AggregateResult { NextCheck = now.AddMinutes(10) };
        aggregator.Aggregate(Arg.Any<CancellationToken>()).Returns(aggregateResult);

        var service = new EnvoyReaderService(
            new TestOutputLogger<EnvoyReaderService>(output),
            Options.Create(new ServiceSettings { AggregatorIntervalInMinutes = 2 }),
            aggregator,
            Substitute.For<IHealthcheckWriter>(),
            clock);
        
        var delayReceived = new TaskCompletionSource<TimeSpan>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        clock.Delay(Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                delayReceived.TrySetResult(call.ArgAt<TimeSpan>(0));
                return Task.Delay(Timeout.InfiniteTimeSpan, call.ArgAt<CancellationToken>(1));
            });

        await service.StartAsync(ct);
        var actualDelay = await delayReceived.Task.WaitAsync(TimeSpan.FromSeconds(1), ct);
        await service.StopAsync(ct);

        Assert.Equal(TimeSpan.FromMinutes(10), actualDelay);
    }
}
