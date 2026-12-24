namespace RepairShop.Application.Common.Events;

/// <summary>
/// Bộ đệm theo scope lưu các Integration Events chỉ được phát SAU KHI giao dịch DB commit thành công.
/// </summary>
public interface IPostCommitEventBuffer
{
    void Enqueue(IIntegrationEvent @event);
    IReadOnlyList<IIntegrationEvent> Drain();
    void Clear();
}

public sealed class PostCommitEventBuffer : IPostCommitEventBuffer
{
    private readonly List<IIntegrationEvent> _events = [];

    public void Enqueue(IIntegrationEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);
        _events.Add(@event);
    }

    public IReadOnlyList<IIntegrationEvent> Drain()
    {
        if (_events.Count == 0)
            return [];

        var snapshot = _events.ToArray();
        _events.Clear();
        return snapshot;
    }

    public void Clear() => _events.Clear();
}
