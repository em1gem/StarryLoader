# Finding classes in the mobile game

## On the PC

The mod kit's `setup` puts the game's assemblies in the folder `.starryloader/Free/assemblies` or `.starryloader/HD/assemblies` in your user folder. Almost everything of interest is in `Assembly-CSharp.dll`.

In Visual Studio, use the Object Browser (Ctrl+Alt+J), or F12 on a class name. [ILSpy](https://github.com/icsharpcode/ILSpy) opens the same files and has a better search.

You will see every class, field and function with its real name and types, but not the code inside the functions: those only call into the game. To learn what a function does, try it:

```csharp
[HarmonyPatch(typeof(Controls), nameof(Controls.StartHoverMode))]
public static class HoverPatch
{
    public static void Prefix(Controls __instance) =>
        Starry<Main>.Logger.Msg($"StartHoverMode at {__instance.transform.position}");
}
```

If a patch never runs, the compiler may have copied that function into its callers. Patch one of those instead.

`[CallerCount(0)]` above a function means that nothing calls it directly. Unity still calls functions such as `Update` and `Start` by name.

Useful places to start: `Controls.Instance` is the player and `MenuController` is the main menu.

## In the running game

[UnityExplorer](https://github.com/em1gem/UnityExplorer/tree/starry) has a version for StarryLoader. It shows the objects in the scene, lets you tap one to select it, changes values while you play, logs calls to a function and runs C# code. There is no download yet, so it has to be built.

## Coming from a PC mod

Class names are mostly the same, but fields and functions may be missing or have different parameters. Remove `using Il2Cpp;`, build, and go through the errors with the Object Browser open.

Don't publish the generated assemblies or put them in your mod's repository. They are made from the game, and everyone can make their own with `setup`.
