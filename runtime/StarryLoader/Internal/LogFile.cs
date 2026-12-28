namespace StarryLoader.Internal;

/// <summary>The log that players can open and share. The one from the run before is kept as <c>Previous.log</c>.</summary>
internal sealed class LogFile
{
    private readonly StreamWriter _writer;

    public LogFile(string directory)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "Latest.log");
        if (File.Exists(path))
        {
            File.Move(path, Path.Combine(directory, "Previous.log"), overwrite: true);
        }
        // Written line by line, so the last lines before a crash are there too.
        _writer = new StreamWriter(path) { AutoFlush = true };
    }

    public void Write(LogLevel level, string line)
    {
        lock (_writer)
        {
            _writer.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {level.ToString().ToUpperInvariant(),-7} {line}");
        }
    }
}
