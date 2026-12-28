using System.Text.Json;
using StarryLoader.Internal;

namespace StarryLoader;

/// <summary>A group of settings, usually one per mod.</summary>
public sealed class PreferenceCategory
{
    private readonly Dictionary<string, Entry> _entries = new();

    internal PreferenceCategory(string identifier, string displayName)
    {
        Identifier = identifier;
        DisplayName = displayName;
    }

    public string Identifier { get; }

    /// <summary>The mod that was running when this was created, if any.</summary>
    internal LoadedMod? Owner { get; } = LoadedMod.Current;

    public string DisplayName { get; }

    public IReadOnlyCollection<Entry> Entries => _entries.Values;

    /// <summary>Creates a setting and gives it its saved value, or <paramref name="defaultValue"/> if it has none.</summary>
    /// <param name="identifier">The name in the file. Changing it loses the saved value.</param>
    /// <param name="defaultValue">Any value that can be written as JSON.</param>
    /// <param name="displayName">The name to show to players.</param>
    /// <param name="description">A longer explanation for players.</param>
    public Entry<T> CreateEntry<T>(string identifier, T defaultValue, string? displayName = null, string? description = null)
    {
        if (_entries.ContainsKey(identifier))
        {
            throw new ArgumentException($"The setting {Identifier}.{identifier} already exists.", nameof(identifier));
        }
        var value = defaultValue;
        if (StarryPreferences.Stored(Identifier, identifier) is { } stored)
        {
            try
            {
                value = stored.Deserialize<T>()!;
            }
            catch (JsonException)
            {
                StarryLogger.Write(LogLevel.Warning, "StarryLoader",
                    $"The saved value of {Identifier}.{identifier} isn't a {typeof(T).Name}, so it is back to its default.");
            }
        }
        var entry = new Entry<T>(identifier, displayName ?? identifier, description, defaultValue, value);
        _entries.Add(identifier, entry);
        return entry;
    }

    internal Entry? Find(string identifier) => _entries.GetValueOrDefault(identifier);

    public Entry<T>? GetEntry<T>(string identifier) => _entries.GetValueOrDefault(identifier) as Entry<T>;
}
