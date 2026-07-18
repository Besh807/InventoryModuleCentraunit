namespace Inventory.API.Logging;

public sealed class InMemoryLoggerProvider(ILogStore store) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new InMemoryLogger(categoryName, store);

    public void Dispose() { }

    private sealed class InMemoryLogger(string category, ILogStore store) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;

            // Skip very noisy framework categories if needed
            if (category.StartsWith("Microsoft.AspNetCore.StaticFiles", StringComparison.Ordinal)
                || category.StartsWith("Microsoft.AspNetCore.Hosting.Diagnostics", StringComparison.Ordinal))
                return;

            store.Add(new LogEntry
            {
                Level = logLevel,
                Category = category,
                Message = formatter(state, exception),
                Exception = exception?.ToString()
            });
        }
    }
}
