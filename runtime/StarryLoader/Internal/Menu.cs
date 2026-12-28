using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace StarryLoader.Internal;

/// <summary>
/// The .NET half of the mod menu. The visible half is made of Android views, in the bootstrap's <c>ModMenu.java</c>. It
/// sends what the player did, and gets back everything it should show.
/// </summary>
internal static class Menu
{
    private static readonly ConcurrentQueue<string> Messages = new();

    /// <summary>Sends the menu's new content to Android.</summary>
    public static Action<string> Show { get; set; } = _ => { };

    public static StartupGuard? Guard { get; set; }

    /// <summary>Shown above the mods.</summary>
    public static string? Notice { get; set; }

    /// <summary>True if no mod will run until the problem in <see cref="Notice"/> is solved.</summary>
    public static bool ModsAreBlocked { get; set; }

    /// <summary>True if no frame will ever process messages, because StarryLoader left the game alone.</summary>
    public static bool HasNoFrames { get; set; }

    /// <summary>Called on Android's own thread, where neither mods nor Unity may run.</summary>
    public static void Receive(string message)
    {
        Messages.Enqueue(message);
        if (HasNoFrames)
        {
            ProcessMessages();
        }
    }

    public static void ProcessMessages()
    {
        while (Messages.TryDequeue(out var message))
        {
            try
            {
                Process(JsonNode.Parse(message)!);
            }
            catch (Exception e)
            {
                StarryLogger.Write(LogLevel.Error, "StarryLoader", $"The mod menu failed: {e}");
            }
        }
    }

    private static void Process(JsonNode message)
    {
        switch ((string)message["action"]!)
        {
            case "enable":
                ModManager.Current?.SetEnabled((string)message["mod"]!, (bool)message["on"]!);
                break;
            case "set":
                if (Set((string)message["category"]!, (string)message["entry"]!, (string)message["value"]!))
                {
                    return;
                }
                break;
            case "button":
                ScreenButtons.Touch((int)message["id"]!, (string)message["change"]!);
                return;
            case "retry":
                Guard?.Reset();
                ModsAreBlocked = false;
                Notice = "Restart the game to load mods.";
                StarryLogger.Write(LogLevel.Info, "StarryLoader", "mods were turned on again");
                break;
        }
        Show(Describe().ToJsonString());
    }

    /// <returns>False if the menu has to go back to the old value.</returns>
    private static bool Set(string category, string identifier, string text)
    {
        if (StarryPreferences.GetCategory(category) is not { } owner || owner.Find(identifier) is not { } entry
            || !SettingValue.TryParse(entry, text, out var value))
        {
            return false;
        }
        try
        {
            entry.BoxedValue = value;
        }
        catch (Exception e)
        {
            var message = $"Changing {entry.DisplayName} failed: {e}";
            if (owner.Owner is { } mod)
            {
                mod.ReportError(message);
            }
            else
            {
                StarryLogger.Write(LogLevel.Error, "StarryLoader", message);
            }
        }
        StarryPreferences.Save();
        // The mod may have limited the value.
        return Equals(entry.BoxedValue, value);
    }

    internal static JsonObject Describe()
    {
        var installed = ModManager.Current?.Installed ?? new List<InstalledMod>();
        var mods = installed.Select(mod => new JsonObject
        {
            ["id"] = mod.Id,
            ["name"] = mod.Name,
            ["detail"] = mod.Version == "" ? "" : $"{mod.Version} by {mod.Author}",
            ["enabled"] = mod.Enabled,
            ["status"] = StatusOf(mod),
            ["settings"] = Settings(StarryPreferences.Categories.Where(category => category.Owner != null && category.Owner == mod.Loaded)),
        });
        return new JsonObject
        {
            ["version"] = StarryEnvironment.LoaderVersion,
            ["notice"] = Notice,
            ["canRetry"] = ModsAreBlocked && Guard is { Mode: not StartMode.Normal },
            ["mods"] = ToJson(mods),
            ["settings"] = Settings(StarryPreferences.Categories.Where(category => category.Owner == null)),
            ["log"] = ToJson(LogHistory.ToArray().Select(line => new JsonObject
            {
                ["level"] = line.Level.ToString(),
                ["text"] = line.Line,
            })),
        };
    }

    private static string StatusOf(InstalledMod mod) => mod switch
    {
        { Problem: { } problem } => problem,
        { Enabled: true, Loaded.StopReason: { } reason } => $"Turned itself off: {reason}",
        { Enabled: false } or { Loaded.IsRunning: true } => "",
        { Loaded.HasFailed: true } => "Stopped after errors. See the log.",
        _ when ModsAreBlocked => "Not running",
        _ => "Restart the game to load it",
    };

    private static JsonArray Settings(IEnumerable<PreferenceCategory> categories) =>
        ToJson(categories.SelectMany(category => category.Entries.Where(entry => !entry.IsHidden).Select(entry => new JsonObject
        {
            ["category"] = category.Identifier,
            ["entry"] = entry.Identifier,
            ["name"] = entry.DisplayName,
            ["description"] = entry.Description,
            ["kind"] = SettingValue.KindOf(entry),
            ["value"] = SettingValue.ToText(entry),
            ["options"] = entry.ValueType.IsEnum ? JsonSerializer.SerializeToNode(Enum.GetNames(entry.ValueType)) : null,
        })));

    private static JsonArray ToJson(IEnumerable<JsonObject> items) => new(items.ToArray<JsonNode?>());
}
