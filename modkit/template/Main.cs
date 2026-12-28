using HarmonyLib;
using StarryLoader;
using UnityEngine;

[assembly: StarryInfo(typeof(MyStarryMod.Main), "MyStarryMod", "1.0.0", "MOD_AUTHOR")]

namespace MyStarryMod;

public class Main : StarryMod
{
    private Entry<string> _message;

    public override void OnInitializeMod()
    {
        // Players can change this in the mod menu.
        _message = StarryPreferences.CreateCategory("MyStarryMod").CreateEntry("message", "Hello from MyStarryMod", "Message");

        // A button on the screen. Use StarryButtons.AddToggle for one that stays on.
        StarryButtons.Add("Hello", () => LoggerInstance.Msg(_message.Value));
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        LoggerInstance.Msg($"Scene {buildIndex}: {sceneName}");
    }
}

// Runs after the game's main menu has been set up.
[HarmonyPatch(typeof(MenuController), nameof(MenuController.Initialize))]
public static class MenuPatch
{
    public static void Postfix(MenuController __instance)
    {
        Starry<Main>.Logger.Msg($"The menu is ready: {__instance.gameObject.name}");
    }
}
