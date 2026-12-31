using UnityEngine;
using EventDelegates = Il2CppSystem.Collections.Generic.List<EventDelegate>;

public class EventDelegate : Il2CppSystem.Object
{
    public EventDelegate(IntPtr pointer) : base(pointer) => throw null!;
    public static EventDelegate Set(EventDelegates list, Callback callback) => throw null!;

    public class Callback : Il2CppSystem.MulticastDelegate
    {
        public Callback(IntPtr pointer) : base(pointer) => throw null!;
        public static implicit operator Callback(Action action) => throw null!;
    }
}

public class UIRect : MonoBehaviour
{
    public UIRect(IntPtr pointer) : base(pointer) => throw null!;
    public float alpha { get => throw null!; set => throw null!; }
    public void SetAnchor(Transform? t) => throw null!;
    public void SetAnchor(GameObject? go) => throw null!;
}

public class UIPanel : UIRect
{
    public UIPanel(IntPtr pointer) : base(pointer) => throw null!;
    public int depth { get => throw null!; set => throw null!; }
    public UIDrawCall.Clipping clipping { get => throw null!; set => throw null!; }
    public Texture2D? clipTexture { get => throw null!; set => throw null!; }
    public Vector2 clipOffset { get => throw null!; set => throw null!; }
    public Vector4 baseClipRegion { get => throw null!; set => throw null!; }
}

public class UIDrawCall : MonoBehaviour
{
    public UIDrawCall(IntPtr pointer) : base(pointer) => throw null!;

    public enum Clipping
    {
        TextureMask = 1,
    }
}

public class UIScrollView : MonoBehaviour
{
    public UIScrollView(IntPtr pointer) : base(pointer) => throw null!;
    public Movement movement { get => throw null!; set => throw null!; }
    public Vector2 customMovement { get => throw null!; set => throw null!; }
    public bool disableDragIfFits { get => throw null!; set => throw null!; }
    public void InvalidateBounds() => throw null!;

    public enum Movement
    {
        Custom = 3,
    }
}

public class UIDragScrollView : MonoBehaviour
{
    public UIDragScrollView(IntPtr pointer) : base(pointer) => throw null!;
    public UIScrollView scrollView { get => throw null!; set => throw null!; }
}

public class UIWidget : UIRect
{
    public UIWidget(IntPtr pointer) : base(pointer) => throw null!;
    public int width { get => throw null!; set => throw null!; }
    public int height { get => throw null!; set => throw null!; }
    public int depth { get => throw null!; set => throw null!; }
    public Color color { get => throw null!; set => throw null!; }
    public Pivot pivot { get => throw null!; set => throw null!; }

    public enum Pivot
    {
        Left = 3,
        Center = 4,
    }
}

public class UILabel : UIWidget
{
    public UILabel(IntPtr pointer) : base(pointer) => throw null!;
    public string text { get => throw null!; set => throw null!; }
    public int fontSize { get => throw null!; set => throw null!; }
    public NGUIText.Alignment alignment { get => throw null!; set => throw null!; }
}

public class UISprite : UIWidget
{
    public UISprite(IntPtr pointer) : base(pointer) => throw null!;
}

public static class NGUIText
{
    public enum Alignment
    {
        Left = 1,
        Center = 2,
    }
}

public static class NGUITools
{
    public static GameObject AddChild(GameObject parent) => throw null!;
    public static void AddWidgetCollider(GameObject go) => throw null!;
    public static void UpdateWidgetCollider(GameObject go, bool considerInactive) => throw null!;
}

public class UIButton : MonoBehaviour
{
    public UIButton(IntPtr pointer) : base(pointer) => throw null!;
    public EventDelegates onClick { get => throw null!; set => throw null!; }
}

public class UIToggle : MonoBehaviour
{
    public UIToggle(IntPtr pointer) : base(pointer) => throw null!;
    public EventDelegates onChange { get => throw null!; set => throw null!; }
    public bool startsActive { get => throw null!; set => throw null!; }
    public int group { get => throw null!; set => throw null!; }
    public bool value { get => throw null!; set => throw null!; }
}

public class UISlider : MonoBehaviour
{
    public UISlider(IntPtr pointer) : base(pointer) => throw null!;
    public EventDelegates onChange { get => throw null!; set => throw null!; }
    public float value { get => throw null!; set => throw null!; }
}

public class UIInput : MonoBehaviour
{
    public UIInput(IntPtr pointer) : base(pointer) => throw null!;
    public EventDelegates onChange { get => throw null!; set => throw null!; }
    public EventDelegates onSubmit { get => throw null!; set => throw null!; }
    public string value { get => throw null!; set => throw null!; }
    public string defaultText { get => throw null!; set => throw null!; }
    public string savedAs { get => throw null!; set => throw null!; }
    public int characterLimit { get => throw null!; set => throw null!; }
    public Validation validation { get => throw null!; set => throw null!; }
    public KeyboardType keyboardType { get => throw null!; set => throw null!; }

    public enum Validation
    {
        None,
    }

    public enum KeyboardType
    {
        Default,
    }
}

public class UITable : MonoBehaviour
{
    public UITable(IntPtr pointer) : base(pointer) => throw null!;
    public void Reposition() => throw null!;
}

public class MenuController : MonoBehaviour
{
    public MenuController(IntPtr pointer) : base(pointer) => throw null!;
    public static MenuController m_instance => throw null!;
    public UIContext GetUIContext() => throw null!;
    public void HideUIContext(UIContext _contextToHide) => throw null!;
    public void LoadChapter0NowFromStart() => throw null!;
    public void LoadChapter1NowFromStart() => throw null!;
    public void LoadChapter2NowFromStart() => throw null!;
    public void LoadChapter3NowFromStart() => throw null!;
    public void LoadChapter4NowFromStart() => throw null!;
    public void LoadChapter5NowFromStart() => throw null!;
    public void LoadChapter6NowFromStart() => throw null!;

    public enum UIContext
    {
        NONE,
    }
}

public class OptionsController : MonoBehaviour
{
    public OptionsController(IntPtr pointer) : base(pointer) => throw null!;
    public static float currentMasterVolumeSliderVal => throw null!;
    public static float currentSFXVolumeSliderVal => throw null!;
}

public class ColorPack : MonoBehaviour
{
    public ColorPack(IntPtr pointer) : base(pointer) => throw null!;

    public enum ColorPackType
    {
        RED, BLUE, GOLD, WHITE, BLACK, CYAN, GREEN, DARK_CYAN, DARK_GREEN, ORANGE, DARK_RED, DARK_BLUE, DARK_YELLOW, YELLOW,
        DARK_PURPLE, DARK_ORANGE, DARK_PINK, BROWN, PINK, GRAY, PURPLE, TOTAL_COLORS,
    }
}
