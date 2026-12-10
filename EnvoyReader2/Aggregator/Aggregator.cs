using Microsoft.Extensions.Logging;
using System.Diagnostics;

internal class Aggregator : IAggregator
{
    private readonly ILogger<Aggregator> logger;
    private readonly ISunriseSunset sunriseSunset;
    private readonly IInputReaders readers;
    private readonly IReadOnlyCollection<IOutputWriter> writers;
    private readonly IClock clock;

    public Aggregator(ILogger<Aggregator> logger, ISunriseSunset sunriseSunset, IInputReaders readers, IEnumerable<IOutputWriter> writers, IClock clock)
    {
        this.logger = logger;
        this.sunriseSunset = sunriseSunset;
        this.readers = readers;
        this.writers = writers as IReadOnlyCollection<IOutputWriter> ?? writers.ToArray();
        this.clock = clock;
    }

    public async Task<AggregateResult> Aggregate(CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Start at {Now}", clock.Now);
        var stopwatch = Stopwatch.StartNew();

        if (sunriseSunset.Usable && !sunriseSunset.IsThereLightOutside(out var nextSunrise))
        {
            logger.LogInformation("It is dark outside");
            return new AggregateResult(nextSunrise);
        }

        var netFreqTask = ReadNetFrequencySafely(cancellationToken);
        var inverterDataTask = ReadInverterData(cancellationToken);
        await Task.WhenAll(inverterDataTask, netFreqTask);

        var inverterData = await inverterDataTask;
        if (inverterData == null)
        {
            logger.LogInformation("No inverter data to write");
            return new AggregateResult();
        }

        var netFreq = await netFreqTask;
        await WriteOutput(inverterData.Value, netFreq, cancellationToken);

        stopwatch.Stop();
        logger.LogInformation("All finished at {Now} in {Elapsed}", clock.Now, stopwatch.Elapsed);

        return new AggregateResult();
    }

    private async Task<InverterData?> ReadInverterData(CancellationToken cancellationToken) =>
        await readers.ReadInverterData(cancellationToken);

    private async Task<float?> ReadNetFrequencySafely(CancellationToken cancellationToken)
    {
        try
        {
            return await readers.ReadNetFrequency(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not read net frequency; continuing without it");
            return null;
        }
    }

    private async Task WriteOutput(InverterData inverterData, float? netFrequency, CancellationToken cancellationToken)
    {
        logger.LogInformation("Write data to {Count} writer(s): {inverterData}, net freqency: {netFrequency}", writers.Count, inverterData, netFrequency);
        var stopwatch = Stopwatch.StartNew();
        await Parallel.ForEachAsync(writers, cancellationToken, async (writer, token) =>
            await writer.Write(inverterData, netFrequency, token));
        stopwatch.Stop();
        logger.LogInformation("Finished writing in {Elapsed}", stopwatch.Elapsed);
    }
}
