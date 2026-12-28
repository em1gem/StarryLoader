using System.Text.Json;
using System.Text.Json.Nodes;
using StarryLoader.Internal;

namespace StarryLoader;

/// <summary>
/// Settings that are kept between runs, in <c>UserData/Preferences.json</c>. They are saved when the player leaves the
/// game, or with <see cref="Save"/>.
/// </summary>
public static class StarryPreferences
{
    private static readonly JsonSerializerOptions Format = new() { WriteIndented = true };
    private static readonly Dictionary<string, PreferenceCategory> AllCategories = new();

    // Everything in the file, including the settings of mods that aren't loaded right now.
    private static JsonObject _stored = new();
    private static string? _path;

    public static IReadOnlyCollection<PreferenceCategory> Categories => AllCategories.Values;

    /// <summary>Creates a category, or returns the one that already has this identifier.</summary>
    public static PreferenceCategory CreateCategory(string identifier, string? displayName = null)
    {
        if (!AllCategories.TryGetValue(identifier, out var category))
        {
            category = new PreferenceCategory(identifier, displayName ?? identifier);
            AllCategories.Add(identifier, category);
        }
        return category;
    }

    public static PreferenceCategory? GetCategory(string identifier) => AllCategories.GetValueOrDefault(identifier);

    public static Entry<T>? GetEntry<T>(string category, string identifier) => GetCategory(category)?.GetEntry<T>(identifier);

    public static void Save()
    {
        if (_path == null)
        {
            return;
        }
        foreach (var category in AllCategories.Values)
        {
            if (_stored[category.Identifier] is not JsonObject values)
            {
                _stored[category.Identifier] = values = new JsonObject();
            }
            foreach (var entry in category.Entries)
            {
                values[entry.Identifier] = entry.ToJson();
            }
        }
        // Android can end the game at any moment, so the old file stays until the new one is complete.
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path + ".new", _stored.ToJsonString(Format));
        File.Move(_path + ".new", _path, overwrite: true);
    }

    internal static void Load(string path)
    {
        _path = path;
        _stored = new JsonObject();
        AllCategories.Clear();
        if (!File.Exists(path))
        {
            return;
        }
        try
        {
            _stored = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new JsonException("Expected { at the start.");
        }
        catch (JsonException e)
        {
            File.Move(path, path + ".broken", overwrite: true);
            StarryLogger.Write(LogLevel.Error, "StarryLoader",
                $"Preferences.json can't be read, so all settings start again. The old file is now Preferences.json.broken. {e.Message}");
        }
    }

    /// <summary>For the loader's own values, which players don't see among the settings.</summary>
    internal static void Store(string category, string entry, JsonNode value)
    {
        if (_stored[category] is not JsonObject values)
        {
            _stored[category] = values = new JsonObject();
        }
        values[entry] = value;
        Save();
    }

    internal static JsonNode? Stored(string category, string entry) => (_stored[category] as JsonObject)?[entry];
}
