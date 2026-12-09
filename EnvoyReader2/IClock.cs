internal interface IClock
{
    DateTimeOffset Now { get; }
    DateTimeOffset UtcNow { get; }
    Task Delay(TimeSpan delay, CancellationToken cancellationToken);
}