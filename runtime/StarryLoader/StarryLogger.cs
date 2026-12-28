using System.Reflection;
using System.Runtime.CompilerServices;
using StarryLoader.Internal;

namespace StarryLoader;

/// <summary>Writes to Android's log and to <c>Latest.log</c>, under the calling mod's name. Patches have no name of their own
/// here, so use <see cref="Starry{T}.Logger"/> in them.</summary>
public static class StarryLogger
{
    /// <summary>Receives finished lines. Set by the loader.</summary>
    internal static Action<LogLevel, string> Output { get; set; } = (_, _) => { };

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Msg(object? message) => Write(LogLevel.Info, NameOf(Assembly.GetCallingAssembly()), message);

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Warning(object? message) => Write(LogLevel.Warning, NameOf(Assembly.GetCallingAssembly()), message);

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Error(object? message) => Write(LogLevel.Error, NameOf(Assembly.GetCallingAssembly()), message);

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Error(string message, Exception exception) =>
        Write(LogLevel.Error, NameOf(Assembly.GetCallingAssembly()), $"{message}\n{exception}");

    internal static void Write(LogLevel level, string source, object? message)
    {
        foreach (var line in (message?.ToString() ?? "null").Split('\n'))
        {
            Output(level, $"[{source}] {line.TrimEnd('\r')}");
        }
    }

    internal static Instance For(Assembly assembly) => new(NameOf(assembly));

    // The runtime can merge a patch into the function that Harmony generates, which belongs to no mod.
    private static string NameOf(Assembly assembly) =>
        assembly.GetCustomAttribute<StarryInfoAttribute>()?.Name ?? "a patch";

    public sealed class Instance
    {
        private readonly string _source;

        public Instance(string name) => _source = name;

        public void Msg(object? message) => Write(LogLevel.Info, _source, message);

        public void Warning(object? message) => Write(LogLevel.Warning, _source, message);

        public void Error(object? message) => Write(LogLevel.Error, _source, message);

        public void Error(string message, Exception exception) => Write(LogLevel.Error, _source, $"{message}\n{exception}");
    }
}
