using Packager.Core.Models;

namespace Packager.Agent;

public sealed class EventBuffer
{
    private readonly int _capacity;
    private readonly Queue<BuildEvent> _events = new();
    private readonly object _gate = new();

    public EventBuffer(int capacity = 100)
    {
        _capacity = capacity;
    }

    public void Add(BuildEvent item)
    {
        lock (_gate)
        {
            _events.Enqueue(item);
            while (_events.Count > _capacity) _events.Dequeue();
        }
    }

    public IReadOnlyList<BuildEvent> Snapshot()
    {
        lock (_gate) return _events.ToArray();
    }
}
