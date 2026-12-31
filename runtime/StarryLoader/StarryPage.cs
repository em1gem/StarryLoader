using StarryLoader.Internal;
using UnityEngine;

namespace StarryLoader;

/// <summary>
/// A page in the game's menu, made with <see cref="StarryUI.AddPage"/>. New controls fill two columns, row by row.
/// </summary>
public class StarryPage
{
    internal const int ColumnWidth = 800, ControlHeight = 100;

    private const int Rows = 6, RowHeight = 115, FirstRow = 285, ColumnDistance = 440;

    // Above the main menu, but below the game's own popups.
    internal const int Depth = 40;

    private static StarryPage? _open;

    private readonly GameObject _page;
    private readonly LoadedMod? _owner;
    private UIPanel? _hidden;
    private StarryPage? _returnTo;
    private int _used;

    internal StarryPage(string title, LoadedMod? owner)
    {
        var menu = GameControls.Menu ?? throw new InvalidOperationException("The game's menu isn't there yet. Check StarryUI.IsReady first.");
        _owner = owner;
        _page = NGUITools.AddChild(menu.gameObject);
        _page.name = title;
        _page.SetActive(false);
        _page.AddComponent<UIPanel>().depth = Depth;
        owner?.CleanUps.Add(() =>
        {
            if (IsOpen)
            {
                Hide();
            }
        });
        GameControls.Own(_page, owner);

        var window = GameControls.Copy("Options/Window", _page.transform, "Window", null);
        // Catches taps that would otherwise go through the page, but none that are for its controls.
        window.GetComponent<UISprite>().depth = -5;
        NGUITools.AddWidgetCollider(window);
        GameControls.Copy("Options/Title", _page.transform, "Title", null).GetComponent<UILabel>().text = title;
        var back = GameControls.Copy("Options/Back", _page.transform, "Back", null).GetComponent<UIButton>();
        EventDelegate.Set(back.onClick, GameControls.Callback(owner, "Back", GoBack));
    }

    /// <summary>True if Back on a page that was opened from this one comes back here.</summary>
    internal bool IsReturnedTo { get; init; }

    /// <summary>For controls at places of your own, with the methods of <see cref="StarryUI"/>.</summary>
    public Transform Transform => _page.transform;

    /// <summary>False if the game has removed the page together with its menu. Make a new one then.</summary>
    public bool Exists => _page != null;

    public bool IsOpen => Exists && _page.activeSelf;

    /// <summary>Opens the page in place of the main menu, or of another mod's page.</summary>
    public void Show()
    {
        if (IsOpen)
        {
            return;
        }
        _returnTo = _open is { IsReturnedTo: true } ? _open : _open?._returnTo;
        HideOpen();
        _open = this;
        var main = GameControls.Menu?.Find("Main");
        if (main != null)
        {
            // Switching it off would make the game slide it out of view. What is invisible gets no taps either.
            _hidden = main.gameObject.GetComponent<UIPanel>();
            _hidden.alpha = 0;
        }
        _page.SetActive(true);
    }

    /// <summary>Closes the page and shows the main menu again.</summary>
    public void Hide()
    {
        _page.SetActive(false);
        if (_hidden != null)
        {
            _hidden.alpha = 1;
        }
        _hidden = null;
        if (_open == this)
        {
            _open = null;
        }
    }

    private void GoBack()
    {
        var target = _returnTo;
        Hide();
        if (target is { Exists: true })
        {
            target.Show();
        }
    }

    /// <summary>Closes the page of any mod that is open.</summary>
    internal static void HideOpen()
    {
        if (_open is { Exists: true })
        {
            _open.Hide();
        }
        _open = null;
    }

    /// <inheritdoc cref="StarryUI.AddLabel(UnityEngine.Transform, string, Vector3, int, int, int)"/>
    public UILabel AddLabel(string text) => StarryUI.AddLabel(Transform, text, Next(), ColumnWidth, 100, 50, _owner);

    /// <inheritdoc cref="StarryUI.AddButton(UnityEngine.Transform, string, Vector3, Action, int, int)"/>
    public UIButton AddButton(string text, Action onTap) => StarryUI.AddButton(Transform, text, Next(), onTap, ColumnWidth, 100, _owner);

    /// <inheritdoc cref="StarryUI.AddToggle(UnityEngine.Transform, string, Vector3, bool, Action{bool}, int)"/>
    public UIToggle AddToggle(string text, bool isOn, Action<bool> onChange) =>
        StarryUI.AddToggle(Transform, text, Next(), isOn, onChange, ColumnWidth, _owner);

    /// <inheritdoc cref="StarryUI.AddSlider(UnityEngine.Transform, string, Vector3, float, Action{float}, int)"/>
    public UISlider AddSlider(string text, float value, Action<float> onChange) =>
        StarryUI.AddSlider(Transform, text, Next(), value, onChange, ColumnWidth, _owner);

    /// <inheritdoc cref="StarryUI.AddChoice(UnityEngine.Transform, string, Vector3, IEnumerable{string}, int, Action{int}, int)"/>
    public StarryChoice AddChoice(string text, IEnumerable<string> options, int selected, Action<int> onChange) =>
        StarryUI.AddChoice(Transform, text, Next(), options, selected, onChange, ColumnWidth, _owner);

    /// <inheritdoc cref="StarryUI.AddInput(UnityEngine.Transform, string, Vector3, string, Action{string}, int)"/>
    public UIInput AddInput(string hint, string value, Action<string> onSubmit) =>
        StarryUI.AddInput(Transform, hint, Next(), value, onSubmit, ColumnWidth, _owner);

    private Vector3 Next()
    {
        var (x, y) = PlaceOf(_used);
        _used++;
        return new Vector3(x, y, 0);
    }

    internal static (float X, float Y) PlaceOf(int number)
    {
        if (number >= Rows * 2)
        {
            throw new InvalidOperationException($"A page has room for {Rows * 2} controls. Put the rest on another page.");
        }
        return GridPlaceOf(number);
    }

    /// <summary>The same places, without an end.</summary>
    internal static (float X, float Y) GridPlaceOf(int number) =>
        (number % 2 == 0 ? -ColumnDistance : ColumnDistance, FirstRow - number / 2 * RowHeight);
}
