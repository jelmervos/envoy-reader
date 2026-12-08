internal interface IAggregator
{
    Task<AggregateResult> Aggregate(CancellationToken cancellationToken = default);
}