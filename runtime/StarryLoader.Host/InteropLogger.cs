#nullable disable
using Microsoft.Extensions.Logging;

namespace StarryLoader.Host;

internal sealed class InteropLogger : ILogger
{
    public IDisposable BeginScope<TState>(TState state) => NoScope.Instance;

    public bool IsEnabled(LogLevel level) => level >= LogLevel.Information;

    public void Log<TState>(LogLevel level, EventId id, TState state, Exception exception,
        Func<TState, Exception, string> formatter)
    {
        if (!IsEnabled(level))
        {
            return;
        }
        var message = $"[interop] {formatter(state, exception)}{(exception == null ? "" : $"\n{exception}")}";
        if (level >= LogLevel.Warning)
        {
            AndroidLog.Error(message);
        }
        else
        {
            AndroidLog.Info(message);
        }
    }

    private sealed class NoScope : IDisposable
    {
        public static readonly NoScope Instance = new();

        public void Dispose()
        {
        }
    }
}
