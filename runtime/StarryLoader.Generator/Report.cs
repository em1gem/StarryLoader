namespace StarryLoader.Generator;

/// <summary>Tells the app or the PC script how far the work is, in lines of a kind and a text.</summary>
internal sealed class Report : IDisposable
{
    private readonly TextWriter _writer;

    public Report(TextWriter writer) => _writer = writer;

    public void Progress(int percent) => Write("progress", percent.ToString());

    public void Write(string kind, string text)
    {
        _writer.WriteLine($"{kind} {text}");
        _writer.Flush();
    }

    public void Dispose() => _writer.Dispose();
}
