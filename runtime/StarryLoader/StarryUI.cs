using System.Reflection;
using System.Runtime.CompilerServices;
using StarryLoader.Internal;
using UnityEngine;

namespace StarryLoader;

/// <summary>
/// Controls for the game's own menu, in the game's style. They disappear if the mod is turned off. Positions are the middle of a
/// control, and the menu is about 2000 wide and 1080 high with 0, 0 in its middle. Everything here belongs on Unity's main thread.
/// </summary>
/// <remarks>The game makes a new menu for some scenes, and controls go away with the old one. Make them in
/// <see cref="StarryMod.OnSceneWasInitialized"/>, if <see cref="IsReady"/> is true and the old ones are gone.</remarks>
public static class StarryUI
{
    /// <summary>True once the game has a menu to add controls to.</summary>
    public static bool IsReady => GameControls.Menu != null;

    /// <summary>Adds an empty page with a title and a Back button. It stays hidden until <see cref="StarryPage.Show"/>.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static StarryPage AddPage(string title) => new(title, Owner(Assembly.GetCallingAssembly()));

    /// <summary>Adds a button to the list on the right of the main menu. There is room for about two in total.</summary>
    /// <param name="text">What it says.</param>
    /// <param name="onTap">For example a page's <see cref="StarryPage.Show"/>.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static UIButton AddMenuButton(string text, Action onTap)
    {
        const string list = "Main/SmallButtons";
        var owner = Owner(Assembly.GetCallingAssembly());
        var parent = GameControls.Menu?.Find(list) ?? throw new InvalidOperationException("The game has no main menu yet.");
        // The game sorts the list by name, and its own names start with 00 to 12.
        var button = MakeButton(GameControls.Copy($"{list}/04_Achievements", parent, $"08_{text}", owner), text, onTap, owner);
        parent.gameObject.GetComponent<UITable>().Reposition();
        return button;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static UILabel AddLabel(Transform parent, string text, Vector3 position, int width = 800, int height = 100, int fontSize = 50) =>
        AddLabel(parent, text, position, width, height, fontSize, Owner(Assembly.GetCallingAssembly()));

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static UIButton AddButton(Transform parent, string text, Vector3 position, Action onTap, int width = 800, int height = 100) =>
        AddButton(parent, text, position, onTap, width, height, Owner(Assembly.GetCallingAssembly()));

    /// <param name="onChange">Receives the new state after each tap, but not the first one.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static UIToggle AddToggle(Transform parent, string text, Vector3 position, bool isOn, Action<bool> onChange, int width = 800) =>
        AddToggle(parent, text, position, isOn, onChange, width, Owner(Assembly.GetCallingAssembly()));

    /// <summary>Adds a slider from 0 to 1.</summary>
    /// <param name="onChange">Receives the new value while a finger moves it, but not the first one.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static UISlider AddSlider(Transform parent, string text, Vector3 position, float value, Action<float> onChange, int width = 800) =>
        AddSlider(parent, text, position, value, onChange, width, Owner(Assembly.GetCallingAssembly()));

    /// <summary>Adds a button that goes to the next of a few options with each tap.</summary>
    /// <param name="onChange">Receives the number of the new option, from 0.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static StarryChoice AddChoice(Transform parent, string text, Vector3 position, IEnumerable<string> options, int selected,
        Action<int> onChange, int width = 800) =>
        AddChoice(parent, text, position, options, selected, onChange, width, Owner(Assembly.GetCallingAssembly()));

    /// <summary>Adds a field to type in. Android's keyboard opens after a tap.</summary>
    /// <param name="hint">What the field says while it is empty.</param>
    /// <param name="onSubmit">Receives the text once the player is done.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static UIInput AddInput(Transform parent, string hint, Vector3 position, string value, Action<string> onSubmit, int width = 800) =>
        AddInput(parent, hint, position, value, onSubmit, width, Owner(Assembly.GetCallingAssembly()));

    /// <summary>Changes the text of a button or another control for good. The game would put its own back, in the player's language.</summary>
    public static void SetText(GameObject control, string text)
    {
        var label = control.GetComponentInChildren<UILabel>(true);
        if (label == null)
        {
            throw new ArgumentException($"{control.name} has no text", nameof(control));
        }
        foreach (var part in label.gameObject.GetComponentsInChildren<Component>(true))
        {
            if (part.GetIl2CppType().Name == "UILocalize")
            {
                UnityEngine.Object.DestroyImmediate(part);
            }
        }
        label.text = text;
    }

    internal static UILabel AddLabel(Transform parent, string text, Vector3 position, int width, int height, int fontSize, LoadedMod? owner)
    {
        var label = GameControls.Copy("Options/Game_Options/Buttons/Music/Label", parent, "Label", owner).GetComponent<UILabel>();
        label.text = text;
        label.fontSize = fontSize;
        Place(label, position, width, height);
        return label;
    }

    internal static UIButton AddButton(Transform parent, string text, Vector3 position, Action onTap, int width, int height, LoadedMod? owner)
    {
        var copy = GameControls.Copy("Options/Other_Options/ChangeSaveSlot", parent, text, owner);
        Place(copy.GetComponent<UISprite>(), position, width, height);
        Place(copy.transform.Find("Label").gameObject.GetComponent<UILabel>(), default, width - 20, height - 10);
        return MakeButton(copy, text, onTap, owner);
    }

    internal static UIToggle AddToggle(Transform parent, string text, Vector3 position, bool isOn, Action<bool> onChange, int width,
        LoadedMod? owner)
    {
        const int boxSize = 90;
        var copy = GameControls.Copy("Options/Game_Options/Assist/Options/0_Smoothing", parent, text, owner);
        var left = -width / 2f;
        var box = copy.transform.Find("Background").gameObject.GetComponent<UISprite>();
        Place(box, new Vector3(left + boxSize / 2f, 0, 0), box.width, box.height);
        var label = copy.transform.Find("Label").gameObject.GetComponent<UILabel>();
        label.text = text;
        label.pivot = UIWidget.Pivot.Left;
        Place(label, new Vector3(left + boxSize + 30, 0, 0), width - boxSize - 30, 98);
        var whole = copy.GetComponent<UIWidget>();
        whole.pivot = UIWidget.Pivot.Center;
        Place(whole, position, width, 100);

        var toggle = copy.GetComponent<UIToggle>();
        toggle.group = 0;
        toggle.startsActive = isOn;
        toggle.value = isOn;
        // The game also reports the state it starts with, and again whenever the page opens.
        EventDelegate.Set(toggle.onChange, GameControls.Callback(owner, text, WhenDifferent(isOn, () => toggle.value, onChange)));
        return toggle;
    }

    internal static UISlider AddSlider(Transform parent, string text, Vector3 position, float value, Action<float> onChange, int width,
        LoadedMod? owner)
    {
        var copy = GameControls.Copy("Options/Game_Options/Buttons/Music", parent, text, owner);
        Place(copy.GetComponent<UISprite>(), position, width, 100);
        var label = copy.transform.Find("Label").gameObject.GetComponent<UILabel>();
        label.text = text;
        Place(label, default, width, 100);
        var bar = copy.transform.Find("Slider").gameObject;
        Place(bar.GetComponent<UISprite>(), default, width, 100);
        bar.transform.Find("Foreground").gameObject.GetComponent<UISprite>().width = width - 4;

        var slider = bar.GetComponent<UISlider>();
        slider.value = value;
        EventDelegate.Set(slider.onChange, GameControls.Callback(owner, text, WhenDifferent(value, () => slider.value, onChange)));
        return slider;
    }

    internal static StarryChoice AddChoice(Transform parent, string text, Vector3 position, IEnumerable<string> options, int selected,
        Action<int> onChange, int width, LoadedMod? owner)
    {
        StarryChoice? choice = null;
        var button = AddButton(parent, text, position, () => choice!.Next(), width, 100, owner);
        var label = button.gameObject.GetComponentInChildren<UILabel>(true);
        return choice = new StarryChoice(text, options, selected, onChange, shown => label.text = shown);
    }

    internal static UIInput AddInput(Transform parent, string hint, Vector3 position, string value, Action<string> onSubmit, int width,
        LoadedMod? owner)
    {
        var copy = GameControls.Copy("Options/Other_Options/Birthdate/Input/Year", parent, hint, owner);
        Place(copy.GetComponent<UISprite>(), position, width, 100);
        var label = copy.GetComponentInChildren<UILabel>(true);
        label.pivot = UIWidget.Pivot.Center;
        Place(label, default, width - 30, 90);
        label.fontSize = 50;

        var input = copy.GetComponent<UIInput>();
        // Without a name to save under, it stays out of the player's settings.
        input.savedAs = "";
        input.validation = UIInput.Validation.None;
        input.keyboardType = UIInput.KeyboardType.Default;
        input.characterLimit = 0;
        input.defaultText = hint;
        input.value = value;
        input.onChange.Clear();
        EventDelegate.Set(input.onSubmit, GameControls.Callback(owner, hint, () => onSubmit(input.value)));
        return input;
    }

    internal static Action WhenDifferent<T>(T first, Func<T> read, Action<T> onChange)
    {
        var last = first;
        return () =>
        {
            var now = read();
            if (EqualityComparer<T>.Default.Equals(now, last))
            {
                return;
            }
            last = now;
            onChange(now);
        };
    }

    private static UIButton MakeButton(GameObject copy, string text, Action onTap, LoadedMod? owner)
    {
        copy.GetComponentInChildren<UILabel>(true).text = text;
        var button = copy.GetComponent<UIButton>();
        EventDelegate.Set(button.onClick, GameControls.Callback(owner, text, onTap));
        return button;
    }

    private static void Place(UIWidget widget, Vector3 position, int width, int height)
    {
        // An anchor would put it back where its original is.
        widget.SetAnchor((Transform?)null);
        widget.width = width;
        widget.height = height;
        widget.transform.localPosition = position;
        // Where it can be touched. The widget's own ResizeCollider does nothing while a page is hidden.
        NGUITools.UpdateWidgetCollider(widget.gameObject, true);
    }

    private static LoadedMod? Owner(Assembly caller) => ModManager.OwnerOf(caller);
}
