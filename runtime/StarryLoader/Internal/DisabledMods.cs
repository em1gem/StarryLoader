using System.Text.Json.Nodes;

namespace StarryLoader.Internal;

/// <summary>The mods that the player turned off, by assembly name.</summary>
internal sealed class DisabledMods
{
    private const string Category = "StarryLoader";
    private const string Key = "disabledMods";

    private readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);

    public DisabledMods()
    {
        if (StarryPreferences.Stored(Category, Key) is JsonArray stored)
        {
            _names.UnionWith(stored.OfType<JsonValue>().Select(value => value.ToString()));
        }
    }

    public bool Contains(string name) => _names.Contains(name);

    public void Set(string name, bool disabled)
    {
        if (disabled ? _names.Add(name) : _names.Remove(name))
        {
            StarryPreferences.Store(Category, Key, new JsonArray(_names.Select(n => (JsonNode?)JsonValue.Create(n)).ToArray()));
        }
    }
}
