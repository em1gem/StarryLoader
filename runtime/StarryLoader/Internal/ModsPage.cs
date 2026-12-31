using UnityEngine;

namespace StarryLoader.Internal;

/// <summary>The page behind the main menu's Mods button. It lists the buttons that mods add with <see cref="StarryUI.AddMenuButton"/>.</summary>
internal static class ModsPage
{
    // The bottom cuts through the seventh row, which shows that there is more.
    private const float Top = 335, Bottom = -400, Width = 1760;

    private static readonly List<GameObject> Buttons = new();

    private static StarryPage? _page;
    private static GameObject? _opener;
    private static UIPanel? _list;

    public static UIButton Add(string text, Action onTap, LoadedMod? owner)
    {
        if (_page is not { Exists: true })
        {
            Make();
        }
        var button = StarryUI.AddButton(_list!.transform, text, default, onTap, StarryPage.ColumnWidth, StarryPage.ControlHeight, owner);
        button.gameObject.AddComponent<UIDragScrollView>().scrollView = _list.gameObject.GetComponent<UIScrollView>();
        Buttons.Add(button.gameObject);
        owner?.CleanUps.Add(() =>
        {
            Buttons.Remove(button.gameObject);
            Arrange();
        });
        Arrange();
        return button;
    }

    private static void Make()
    {
        const string menuList = "Main/SmallButtons";
        var menu = GameControls.Menu?.Find(menuList) ?? throw new InvalidOperationException("The game has no main menu yet.");
        Buttons.Clear();
        _page = new StarryPage("Mods", null) { IsReturnedTo = true };

        var list = NGUITools.AddChild(_page.Transform.gameObject);
        list.name = "List";
        _list = list.AddComponent<UIPanel>();
        _list.depth = StarryPage.Depth + 1;
        // The game has no shader for NGUI's other ways to cut a list off. All its own lists share this mask.
        _list.clipping = UIDrawCall.Clipping.TextureMask;
        _list.clipTexture = GameControls.Menu!.gameObject.GetComponentsInChildren<UIPanel>(true)
            .Select(panel => panel.clipTexture).FirstOrDefault(mask => mask != null);
        _list.baseClipRegion = new Vector4(0, (Top + Bottom) / 2, Width, Top - Bottom);
        var scroll = list.AddComponent<UIScrollView>();
        // Vertical would turn into Horizontal as soon as the page opens.
        scroll.movement = UIScrollView.Movement.Custom;
        scroll.customMovement = new Vector2(0, 1);
        scroll.disableDragIfFits = true;
        // For fingers that start between the buttons.
        _page.Transform.Find("Window").gameObject.AddComponent<UIDragScrollView>().scrollView = scroll;

        // The game sorts the list by name, and its own names start with 00 to 12.
        _opener = GameControls.Copy($"{menuList}/04_Achievements", menu, "08_Mods", null);
        StarryUI.MakeButton(_opener, "Mods", Open, null);
    }

    private static void Open()
    {
        Arrange();
        _list!.transform.localPosition = default;
        _list.clipOffset = default;
        _page!.Show();
    }

    /// <summary>Closes gaps, and takes the Mods button away while it has nothing to show.</summary>
    private static void Arrange()
    {
        if (_page is not { Exists: true })
        {
            return;
        }
        Buttons.RemoveAll(button => button == null);
        var used = 0;
        foreach (var button in Buttons.Where(button => button.activeSelf))
        {
            var (x, y) = StarryPage.GridPlaceOf(used++);
            button.transform.localPosition = new Vector3(x, y, 0);
        }
        _list!.gameObject.GetComponent<UIScrollView>().InvalidateBounds();
        if (_opener != null)
        {
            _opener.SetActive(used > 0);
            _opener.transform.parent.gameObject.GetComponent<UITable>().Reposition();
        }
        if (used == 0 && _page.IsOpen)
        {
            _page.Hide();
        }
    }
}
