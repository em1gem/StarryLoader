using UnityEngine;
using Object = UnityEngine.Object;

namespace StarryLoader.Internal;

/// <summary>Makes new controls for the game's menu out of the ones it has, which keeps their looks, sizes and animations.</summary>
internal static class GameControls
{
    // These tie a control to what it does in the game. One left behind could change the player's options.
    private static readonly HashSet<string> GameParts = new()
    {
        "UILocalize", "ButtonController", "OptionsButton", "UISavedOption", "BirthYearValidator", "UIKeyNavigation", "UIForwardEvents",
        "FractalTooltip", "TooltipEventForward", "TweenPosition", "LocalPositionOnEnable", "UISoundVolume",
    };

    private static GameObject? _workshop;

    /// <summary>What all pages of the game's menu are in, or null while the game has no menu.</summary>
    public static Transform? Menu
    {
        get
        {
            var menu = MenuController.m_instance;
            return menu == null ? null : menu.transform.Find("Camera/Holder");
        }
    }

    /// <summary>Copies a control of the menu without what it does.</summary>
    /// <param name="template">Its path below <see cref="Menu"/>.</param>
    public static GameObject Copy(string template, Transform parent, string name, LoadedMod? owner)
    {
        var menu = Menu ?? throw new InvalidOperationException("The game's menu isn't there yet. Check StarryUI.IsReady first.");
        var original = menu.Find(template);
        if (original == null)
        {
            throw new InvalidOperationException($"The game's menu has no \"{template}\". This version of the game may have changed it.");
        }

        // In here nothing wakes up before the game's parts are gone.
        if (_workshop == null)
        {
            _workshop = new GameObject("StarryUI");
            _workshop.SetActive(false);
            Object.DontDestroyOnLoad(_workshop);
        }
        var copy = Object.Instantiate(original.gameObject, _workshop.transform, false);
        copy.name = name;
        foreach (var part in copy.GetComponentsInChildren<Component>(true))
        {
            if (part != null && GameParts.Contains(part.GetIl2CppType().Name))
            {
                Object.DestroyImmediate(part);
            }
        }
        copy.SetActive(true);
        copy.transform.SetParent(parent, false);
        Own(copy, owner);
        return copy;
    }

    /// <summary>Removes the control together with its mod.</summary>
    public static void Own(GameObject control, LoadedMod? owner) => owner?.CleanUps.Add(() =>
    {
        // The game may have removed it already, together with its menu.
        if (control != null)
        {
            Object.Destroy(control);
        }
    });

    /// <summary>Lets the game call a mod, with the mod's own error handling.</summary>
    public static EventDelegate.Callback Callback(LoadedMod? owner, string control, Action action) => new Action(() =>
    {
        if (owner == null)
        {
            action();
        }
        else
        {
            owner.Run($"The control {control}", _ => action());
        }
    });
}
