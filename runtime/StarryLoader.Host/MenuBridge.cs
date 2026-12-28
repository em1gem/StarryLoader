using System.Runtime.InteropServices;
using StarryLoader.Internal;

namespace StarryLoader.Host;

/// <summary>Connects the menu to its Android half, through the native bootstrap.</summary>
internal static unsafe partial class MenuBridge
{
    public static void Connect()
    {
        Menu.Show = content => Show(content, content.Length);
        Connect(&Receive);
    }

    [UnmanagedCallersOnly]
    private static void Receive(char* message, int length)
    {
        try
        {
            Menu.Receive(new string(message, 0, length));
        }
        catch (Exception e)
        {
            AndroidLog.Error($"[menu] {e}");
        }
    }

    [LibraryImport("libstarry.so", EntryPoint = "starry_menu_connect")]
    private static partial void Connect(delegate* unmanaged<char*, int, void> receive);

    [LibraryImport("libstarry.so", EntryPoint = "starry_menu_show", StringMarshalling = StringMarshalling.Utf16)]
    private static partial void Show(string content, int length);
}
