using System.Text.Json;
using System.Text.Json.Nodes;

namespace StarryLoader.Internal;

/// <summary>A JSON file with settings, by category.</summary>
internal sealed class PreferencesFile
{
    private static readonly JsonSerializerOptions Format = new() { WriteIndented = true };

    private readonly string _path;

    // Everything in the file, including the settings of mods that aren't loaded right now.
    private readonly JsonObject _stored;

    public PreferencesFile(string path)
    {
        _path = path;
        _stored = Read(path);
    }

    public JsonNode? Get(string category, string entry) => (_stored[category] as JsonObject)?[entry];

    public void Set(string category, string entry, JsonNode? value)
    {
        if (_stored[category] is not JsonObject values)
        {
            _stored[category] = values = new JsonObject();
        }
        values[entry] = value;
    }

    public void Remove(string category, string entry) => (_stored[category] as JsonObject)?.Remove(entry);

    public void Save()
    {
        // Android can end the game at any moment, so the old file stays until the new one is complete.
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path + ".new", _stored.ToJsonString(Format));
        File.Move(_path + ".new", _path, overwrite: true);
    }

    private static JsonObject Read(string path)
    {
        if (!File.Exists(path))
        {
            return new JsonObject();
        }
        try
        {
            return JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new JsonException("Expected { at the start.");
        }
        catch (JsonException e)
        {
            File.Move(path, path + ".broken", overwrite: true);
            var name = Path.GetFileName(path);
            StarryLogger.Write(LogLevel.Error, "StarryLoader",
                $"{name} can't be read, so its settings start again. The old file is now {name}.broken. {e.Message}");
            return new JsonObject();
        }
    }
}
