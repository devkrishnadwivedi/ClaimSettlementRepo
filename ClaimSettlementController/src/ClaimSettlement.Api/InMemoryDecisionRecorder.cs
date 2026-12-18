using System.Collections.Concurrent;
namespace ClaimSettlement.Api;
public sealed class InMemoryDecisionRecorder : IDecisionRecorder
{
    private readonly ConcurrentQueue<SettlementDecision> _items = new();
    public IReadOnlyList<SettlementDecision> Snapshot() => _items.ToArray();
    public Task RecordAsync(SettlementDecision decision, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _items.Enqueue(decision);
        return Task.CompletedTask;
    }
}
