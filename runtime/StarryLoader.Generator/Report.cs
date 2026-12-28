namespace StarryLoader.Generator;

/// <summary>Tells the app how far the work is. The app reads the last line of the file.</summary>
internal sealed class Report : IDisposable
{
    private readonly StreamWriter _writer;

    public Report(string path) => _writer = new StreamWriter(path) { AutoFlush = true };

    public void Progress(int percent) => Write("progress", percent.ToString());

    public void Write(string kind, string text) => _writer.WriteLine($"{kind} {text}");

    public void Dispose() => _writer.Dispose();
}
