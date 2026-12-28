using UnityEngine;

namespace StarryLoader;

/// <summary>Where things are, and what the mod is running on.</summary>
public static class StarryEnvironment
{
    /// <summary>StarryLoader's folder: <c>Android/data/(game)/files/StarryLoader</c>.</summary>
    public static string BaseDirectory { get; internal set; } = "";

    public static string ModsDirectory => Path.Combine(BaseDirectory, "Mods");

    /// <summary>Libraries that mods need. They are not mods themselves.</summary>
    public static string UserLibsDirectory => Path.Combine(BaseDirectory, "UserLibs");

    /// <summary>For the files that mods create.</summary>
    public static string UserDataDirectory => Path.Combine(BaseDirectory, "UserData");

    public static string LoaderVersion => typeof(StarryEnvironment).Assembly.GetName().Version!.ToString(3);

    public static string GameVersion => Application.version;

    public static string UnityVersion => Application.unityVersion;
}
