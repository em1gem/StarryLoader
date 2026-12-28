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

## What is called what

| MelonLoader | StarryLoader |
|---|---|
| `MelonMod` | `StarryMod` |
| `[assembly: MelonInfo(typeof(Core), "Name", "1.0", "Author")]` | `[assembly: StarryInfo(typeof(Core), "Name", "1.0", "Author")]` |
| `[assembly: MelonGame(...)]`, `MelonColor` | not needed |
| `OnInitializeMelon`, `OnLateInitializeMelon`, `OnDeinitializeMelon` | `OnInitializeMod`, `OnLateInitializeMod`, `OnDeinitializeMod` |
| `OnUpdate`, `OnFixedUpdate`, `OnLateUpdate`, `OnGUI`, `OnSceneWasLoaded`, `OnSceneWasInitialized`, `OnSceneWasUnloaded` | same |
| `OnApplicationQuit` | `OnPause` (see below) |
| `MelonEvents.OnGUI.Subscribe(...)` | override `OnGUI` |
| `LoggerInstance`, `HarmonyInstance` | same |
| `MelonLogger` | `StarryLogger`, but in patches `Starry<Main>.Logger` |
| `Melon<Core>.Instance` | `Starry<Main>.Instance` |
| `MelonCoroutines` | `StarryCoroutines` |
| `MelonPreferences`, `MelonPreferences_Entry<T>` | `StarryPreferences`, `Entry<T>` |
| `MelonEnvironment` | `StarryEnvironment` |
| `[RegisterTypeInIl2Cpp]` | same, with `using StarryLoader;` |
| `using Il2Cpp;`, `using Il2CppTMPro;` | no prefix: remove the first, `using TMPro;` for the second |
| `Il2CppSystem` | same |

`[HarmonyPatch]` classes are applied for you, with prefixes, postfixes and finalizers.

## What is different on Android

- **No keyboard.** Use `StarryButtons.Add` and `AddToggle` for buttons on the screen. In levels, `GUI.Button` and `Input.GetMouseButton` don't react to fingers; `Input.GetTouch` does.
- **Save in `OnPause`.** Android can end a game in the background without telling it. Settings are saved for you.
- **Only the game's own functions can be patched.** Transpilers and patches on .NET methods are refused with an error in the log.
- **Unity functions that the game doesn't use may be missing.** They are stripped from the build.
- **Keep the project on `net6.0`.** With a newer target, `new WaitForSeconds(1)` picks the wrong constructor and crashes the game.
- **The mobile game isn't the PC game.** Classes and scenes can differ, see [Finding classes](finding-classes.md). The Free and HD editions differ too: build for the other one with `-Edition Free` or `-Edition HD`.
- **Not there yet:** load order, dependencies between mods and a helper for native hooks. AssetBundles are untested.

A mod that fails ten times is turned off until the game restarts. If the game doesn't start any more, the command `safe` starts it once without mods.

Libraries from NuGet are sent along by `deploy`. Players have to get them into `UserLibs` themselves, so it's better to do without.
