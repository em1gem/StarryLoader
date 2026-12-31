# Coming from MelonLoader

StarryLoader mods are C# class libraries with Harmony patches, like MelonLoader mods. PC mods don't run as they are: they have to be rebuilt against the mobile game.

## First mod

You need Java 17 or later, the .NET SDK 9 or later (Visual Studio 2022 has it) and `adb`. To get `adb`, use `winget install Google.PlatformTools` on Windows, `brew install --cask android-platform-tools` on macOS, or the package `adb` or `android-tools` on Linux. The game must be on your phone, with USB debugging on.

Unpack `StarryLoader-modkit.zip` from the [Releases page](https://github.com/em1gem/StarryLoader/releases) somewhere it can stay, open a terminal in it and run this in PowerShell on Windows:

```powershell
.\starry.ps1 setup
.\starry.ps1 new MyMod
.\starry.ps1 deploy MyMod
```

On Linux and macOS it is `bash starry.sh setup` and so on, with the same commands. Options are written `--edition HD` instead of `-Edition HD`. This script hasn't been tried on a real Linux or Mac computer yet.

`setup` makes a second, modded copy of your game called "Starry Dev". `deploy` builds the mod, sends it, restarts that copy and shows the log. In Visual Studio on Windows, pick **StarryLoader Mod** under New Project; Ctrl+F5 then does the same as `deploy`.

If Windows refuses to run the script: `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`, then `Unblock-File .\starry.ps1`.

After a game update, run `setup` again and rebuild your mods.

## Before you share a mod

Say where players can report bugs in it, for example a Discord thread or a GitHub page. StarryLoader tells them to go to the author in `StarryInfo`, so use a name they can find. Bugs in mods must not go to `/bug` in the game's Discord.

## What is called what

| MelonLoader | StarryLoader |
|---|---|
| `MelonMod` | `StarryMod` |
| `[assembly: MelonInfo(typeof(Core), "Name", "1.0", "Author")]` | `[assembly: StarryInfo(typeof(Core), "Name", "1.0", "Author")]` |
| `[assembly: MelonGame(...)]`, `MelonColor` | not needed |
| `MelonPriority`, `MelonAdditionalDependencies`, `MelonOptionalDependencies`, `MelonIncompatibleAssemblies` | `StarryPriority`, `StarryDependencies`, `StarryOptionalDependencies`, `StarryIncompatibleMods` |
| `MelonGameVersion`, `VerifyLoaderVersion` | `StarryGameVersion`, `StarryLoaderVersion` |
| `HarmonyDontPatchAll` | same |
| `OnEarlyInitializeMelon`, `OnPreferencesSaved` | `OnEarlyInitializeMod`, `OnPreferencesSaved` |
| `OnInitializeMelon`, `OnLateInitializeMelon`, `OnDeinitializeMelon` | `OnInitializeMod`, `OnLateInitializeMod`, `OnDeinitializeMod` |
| `OnUpdate`, `OnFixedUpdate`, `OnLateUpdate`, `OnGUI`, `OnSceneWasLoaded`, `OnSceneWasInitialized`, `OnSceneWasUnloaded` | same |
| `OnApplicationQuit` | `OnPause` (see below) |
| `MelonEvents.OnGUI.Subscribe(...)` | `StarryEvents.OnGUI.Subscribe(...)` |
| `RegisteredMelons`, `FindMelon`, `Unregister` | `RegisteredMods`, `FindMod`, `Unregister` |
| `NativeHook<T>` | same, but it takes the delegate itself and not a pointer to it |
| `LoggerInstance`, `HarmonyInstance` | same |
| `MelonLogger` | `StarryLogger`, but in patches `Starry<Main>.Logger` |
| `Melon<Core>.Instance` | `Starry<Main>.Instance` |
| `MelonCoroutines` | `StarryCoroutines` |
| `MelonPreferences`, `MelonPreferences_Entry<T>` | `StarryPreferences`, `Entry<T>` |
| `is_hidden`, `ValueRange<T>` in `CreateEntry` | `entry.IsHidden = true`, `entry.Validator = new ValueRange<int>(1, 10)` |
| `MelonEnvironment` | `StarryEnvironment` |
| `Il2CppAssetBundleManager` | `StarryBundle` (see below) |
| `[RegisterTypeInIl2Cpp]` | same, with `using StarryLoader;` |
| `using Il2Cpp;`, `using Il2CppTMPro;` | no prefix: remove the first, `using TMPro;` for the second |
| `Il2CppSystem` | same |

`[HarmonyPatch]` classes are applied for you, with prefixes, postfixes and finalizers.

## What is different on Android

- **No keyboard.** Use `StarryButtons.Add` and `AddToggle` for buttons on the screen. For pages in the game's own menu, see [Menus and game helpers](game-helpers.md). In levels, `GUI.Button` and `Input.GetMouseButton` don't react to fingers; `Input.GetTouch` does.
- **Save in `OnPause`.** Android can end a game in the background without telling it. Settings are saved for you.
- **Only the game's own functions can be patched.** Transpilers and patches on .NET methods are refused with an error in the log.
- **Unity functions that the game doesn't use may be missing.** They are stripped from the build.
- **Keep the project on `net6.0`.** With a newer target, `new WaitForSeconds(1)` picks the wrong constructor and crashes the game.
- **The mobile game isn't the PC game.** Classes and scenes can differ, see [Finding classes](finding-classes.md).
- **One DLL normally works in both editions.** Try it in each with `-Edition Free` and `-Edition HD`. You only need two builds if the mod uses something that one edition lacks.
- **There are no plugins.** Use `OnEarlyInitializeMod` with a low `StarryPriority` for what has to run before other mods.

A mod that fails ten times is turned off until the game restarts. If the game doesn't start any more, the command `safe` starts it once without mods.

Libraries from NuGet are sent along by `deploy`. Players have to get them into `UserLibs` themselves, so it's better to do without.

## AssetBundles (from 0.2.0)

The mobile game can't open AssetBundles any more, so StarryLoader reads them itself. Add the file to the project as an embedded resource, then:

```csharp
private Task<StarryBundle> _bundle;

public override void OnInitializeMod() =>
    _bundle = Task.Run(() => StarryBundle.LoadResource("portal gun"));

public override void OnSceneWasLoaded(int buildIndex, string sceneName)
{
    var gun = Object.Instantiate(_bundle.Result.Load<GameObject>("PortalGun"));
}
```

`Task.Run` reads the file while the game starts, instead of making the player wait. `StarryBundle.Load` takes a `byte[]`. `Load<T>` belongs on the main thread, after the first scene has loaded.

| In the bundle | |
|---|---|
| Prefabs | With their objects, positions, names and layers |
| Models | With bones, but without blend shapes. Turn Mesh Compression off |
| Textures | Android formats as they are. The PC formats DXT1 and DXT5 are converted, to at most 1024 pixels. Other PC formats don't work |
| Materials | With the game's own shader of the same name, or `Standard` if it has none |
| Sounds, particles, animations, scripts, colliders | Left out, with a warning in the log. For sounds, see the end of this page |

Bundles made for the PC work, but build them for Android if you can: that takes less memory and keeps textures sharp. Unity 2020 or newer is needed.

In levels, `Camera.main` only draws layers 8 and 15. Put what the player holds on layer 15.

## Sounds (from 0.2.0)

The mobile game can't make AudioClips. Embed the sound as WAV, OGG or MP3, and let Android play it:

```csharp
_shot = StarrySound.LoadResource("shot.wav"); // In OnInitializeMod.
_shot.Play(volume: 0.8f);
```

That is for effects of up to about five seconds. They sound the same everywhere in the level.
