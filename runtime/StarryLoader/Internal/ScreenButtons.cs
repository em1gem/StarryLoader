using System.Text.Json.Nodes;

namespace StarryLoader.Internal;

/// <summary>The .NET half of the mods' buttons. The visible half is in the bootstrap's <c>ModButtons.java</c>.</summary>
internal static class ScreenButtons
{
    private static readonly Dictionary<int, StarryButton> Buttons = new();
    private static int _lastId;

    /// <summary>True if Android still has to be told about a change.</summary>
    public static bool HaveChanged { get; set; }

    public static T Add<T>(T button) where T : StarryButton
    {
        Buttons.Add(++_lastId, button);
        HaveChanged = true;
        return button;
    }

    public static void Remove(StarryButton button) => RemoveWhere(other => other == button);

    public static void RemoveOf(LoadedMod mod) => RemoveWhere(button => button.Owner == mod);

    public static void Clear() => RemoveWhere(_ => true);

    /// <summary>Handles what a finger did. The button can be gone already, because messages wait for the next frame.</summary>
    public static void Touch(int id, string change)
    {
        if (!Buttons.TryGetValue(id, out var button) || !button.Visible)
        {
            return;
        }
        button.IsHeld = change == "down";
        if (change != "tap")
        {
            return;
        }
        if (button.Owner is { } mod)
        {
            mod.Run($"The button {button.Text}", _ => button.Tap());
        }
        else
        {
            button.Tap();
        }
    }

    /// <summary>Sends all changes of a frame at once.</summary>
    public static void ShowChanges()
    {
        if (!HaveChanged)
        {
            return;
        }
        HaveChanged = false;
        var list = Buttons.Where(pair => pair.Value.Visible).Select(pair => (JsonNode?)new JsonObject
        {
            ["id"] = pair.Key,
            ["key"] = pair.Value.Key,
            ["text"] = pair.Value.Text,
            ["on"] = (pair.Value as StarryToggle)?.IsOn,
        });
        Menu.Show(new JsonObject { ["buttons"] = new JsonArray(list.ToArray()) }.ToJsonString());
    }

    private static void RemoveWhere(Func<StarryButton, bool> matches)
    {
        foreach (var (id, button) in Buttons.Where(pair => matches(pair.Value)).ToList())
        {
            Buttons.Remove(id);
            button.IsHeld = false;
            HaveChanged = true;
        }
    }
}
