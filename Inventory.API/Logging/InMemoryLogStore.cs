namespace Inventory.API.Logging;

public sealed class LogEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public LogLevel Level { get; init; }
    public string Category { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string? Exception { get; init; }
}

public interface ILogStore
{
    void Add(LogEntry entry);
    IReadOnlyList<LogEntry> Query(LogLevel? minLevel = null, string? search = null, int take = 200);
    void Clear();
    int Count { get; }
}

public sealed class InMemoryLogStore : ILogStore
{
    private readonly object _lock = new();
    private readonly LinkedList<LogEntry> _entries = new();
    private const int MaxEntries = 1000;

    public int Count
    {
        get { lock (_lock) return _entries.Count; }
    }

    public void Add(LogEntry entry)
    {
        lock (_lock)
        {
            _entries.AddFirst(entry);
            while (_entries.Count > MaxEntries)
                _entries.RemoveLast();
        }
    }

    public IReadOnlyList<LogEntry> Query(LogLevel? minLevel = null, string? search = null, int take = 200)
    {
        lock (_lock)
        {
            IEnumerable<LogEntry> q = _entries;

            if (minLevel.HasValue)
                q = q.Where(e => e.Level >= minLevel.Value);

            if (!string.IsNullOrWhiteSpace(search))
            {
                q = q.Where(e =>
                    e.Message.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || e.Category.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || (e.Exception?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            return q.Take(Math.Clamp(take, 1, MaxEntries)).ToList();
        }
    }

    public void Clear()
    {
        lock (_lock) _entries.Clear();
    }
}
