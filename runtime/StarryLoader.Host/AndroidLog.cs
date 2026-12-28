using System.Runtime.InteropServices;

namespace StarryLoader.Host;

internal static partial class AndroidLog
{
    private const int PriorityInfo = 4;
    private const int PriorityWarning = 5;
    private const int PriorityError = 6;

    public static void Info(string message) => Write(PriorityInfo, "StarryLoader", message);

    public static void Warning(string message) => Write(PriorityWarning, "StarryLoader", message);

    public static void Error(string message) => Write(PriorityError, "StarryLoader", message);

    [LibraryImport("liblog.so", EntryPoint = "__android_log_write", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Write(int priority, string tag, string message);
}
