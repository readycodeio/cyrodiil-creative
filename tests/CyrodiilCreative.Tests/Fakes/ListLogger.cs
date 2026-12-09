using Microsoft.Extensions.Logging;

namespace CyrodiilCreative.Tests.Fakes;

// Keeps what is logged, so a test sees an error the code only logs.
internal sealed class ListLogger : ILogger
{
    private readonly List<Line> _lines = [];

    public IReadOnlyList<string> Errors
    {
        get
        {
            lock (_lines)
                return _lines.Where(line => line.Level >= LogLevel.Error).Select(line => line.Text).ToList();
        }
    }

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        lock (_lines)
            _lines.Add(new Line(logLevel, formatter(state, exception) + (exception is null ? string.Empty : $" {exception}")));
    }

    // A line logged, at its level.
    private readonly record struct Line(LogLevel Level, string Text);
}
