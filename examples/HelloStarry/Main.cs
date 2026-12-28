using HarmonyLib;
using StarryLoader;
using UnityEngine;

[assembly: StarryInfo(typeof(HelloStarry.Main), "Hello Starry", "1.0.0", "StarryLoader", OffByDefault = true)]

namespace HelloStarry;

public class Main : StarryMod
{
    private Entry<string> _greeting;
    private StarryToggle _toggle;

    public override void OnInitializeMod()
    {
        _greeting = StarryPreferences.CreateCategory("HelloStarry").CreateEntry("greeting", "Hello from StarryLoader");
        _toggle = StarryButtons.AddToggle("Hello", true);
        LoggerInstance.Msg(_greeting.Value);
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        LoggerInstance.Msg($"Scene {buildIndex}: {sceneName}");
    }

    public override void OnGUI()
    {
        if (_toggle.IsOn)
        {
            GUI.Label(new Rect(40, 40, 800, 60), _greeting.Value);
        }
    }
}

[HarmonyPatch(typeof(MenuController), nameof(MenuController.Initialize))]
public static class MenuPatch
{
    public static void Postfix(MenuController __instance)
    {
        Starry<Main>.Logger.Msg($"The menu is ready: {__instance.gameObject.name}");
    }
}
