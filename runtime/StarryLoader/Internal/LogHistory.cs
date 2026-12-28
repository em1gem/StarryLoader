namespace StarryLoader.Internal;

/// <summary>The newest log lines, for the mod menu.</summary>
internal static class LogHistory
{
    private const int MaxLines = 300;

    private static readonly Queue<(LogLevel Level, string Line)> Lines = new();

    public static void Add(LogLevel level, string line)
    {
        lock (Lines)
        {
            Lines.Enqueue((level, line));
            if (Lines.Count > MaxLines)
            {
                Lines.Dequeue();
            }
        }
    }

    public static (LogLevel Level, string Line)[] ToArray()
    {
        lock (Lines)
        {
            return Lines.ToArray();
        }
    }
}
