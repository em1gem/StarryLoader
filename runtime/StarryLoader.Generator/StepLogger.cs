#nullable disable
using Microsoft.Extensions.Logging;

namespace StarryLoader.Generator;

/// <summary>Turns the names of Il2CppInterop's steps into progress. It has no other way to follow them.</summary>
internal sealed class StepLogger : ILogger
{
    // Shares of the time, measured on a phone.
    private static readonly (string Step, int Percent)[] Steps =
    {
        ("Creating members", 46),
        ("Filling method parameters", 63),
        ("Creating field accessors", 68),
        ("Filling methods", 73),
        ("Writing assemblies", 79),
        ("Writing method pointer map", 99),
    };

    private readonly Report _report;

    public StepLogger(Report report) => _report = report;

    public IDisposable BeginScope<TState>(TState state) => null;

    public bool IsEnabled(LogLevel level) => level >= LogLevel.Information;

    public void Log<TState>(LogLevel level, EventId id, TState state, Exception exception, Func<TState, Exception, string> formatter)
    {
        var message = formatter(state, exception);
        foreach (var (step, percent) in Steps)
        {
            if (message.StartsWith(step, StringComparison.Ordinal))
            {
                _report.Progress(percent);
            }
        }
    }
}
