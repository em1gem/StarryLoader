namespace StarryLoader.Internal;

/// <summary>A problem that the message explains fully, so the log needs no stack trace.</summary>
internal sealed class ModException : Exception
{
    public ModException(string message) : base(message)
    {
    }
}
