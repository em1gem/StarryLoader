using StarryLoader.Internal;

namespace StarryLoader;

/// <summary>
/// Settings that are kept between runs, in <c>UserData/Preferences.json</c>. They are saved when the player leaves the
/// game, or with <see cref="Save"/>.
/// </summary>
public static class StarryPreferences
{
    private static readonly Dictionary<string, PreferenceCategory> AllCategories = new();
    private static readonly Dictionary<string, PreferencesFile> Files = new();

    private static string? _path;
    private static bool _saving;

    public static IReadOnlyCollection<PreferenceCategory> Categories => AllCategories.Values;

    /// <summary>Creates a category, or returns the one that already has this identifier.</summary>
    public static PreferenceCategory CreateCategory(string identifier, string? displayName = null)
    {
        if (!AllCategories.TryGetValue(identifier, out var category))
        {
            category = new PreferenceCategory(identifier, displayName ?? identifier, _path == null ? null : FileAt(_path));
            AllCategories.Add(identifier, category);
        }
        return category;
    }

    public static PreferenceCategory? GetCategory(string identifier) => AllCategories.GetValueOrDefault(identifier);

    public static Entry<T>? GetEntry<T>(string category, string identifier) => GetCategory(category)?.GetEntry<T>(identifier);

    public static void Save()
    {
        // A mod may save again in OnPreferencesSaved.
        if (_saving)
        {
            return;
        }
        _saving = true;
        try
        {
            foreach (var category in AllCategories.Values)
            {
                category.Store();
            }
            foreach (var file in Files.Values)
            {
                file.Save();
            }
            ModManager.Current?.Run(nameof(StarryMod.OnPreferencesSaved), static mod => mod.OnPreferencesSaved());
        }
        finally
        {
            _saving = false;
        }
    }

    internal static void Load(string path)
    {
        _path = path;
        AllCategories.Clear();
        Files.Clear();
        FileAt(path);
    }

    internal static PreferencesFile FileAt(string path)
    {
        path = Path.GetFullPath(path);
        if (!Files.TryGetValue(path, out var file))
        {
            file = new PreferencesFile(path);
            Files.Add(path, file);
        }
        return file;
    }
}
