using System.Reflection;
using System.Runtime.CompilerServices;
using StarryLoader.Internal;

namespace StarryLoader;

/// <summary>
/// Buttons over the game, since phones have no keys to press. Players can drag them, and they stay where they were put.
/// They disappear if the mod is turned off. Everything here belongs on Unity's main thread.
/// </summary>
public static class StarryButtons
{
    /// <summary>Adds a button.</summary>
    /// <param name="text">What it says. Its place on the screen is also remembered under this text.</param>
    /// <param name="onTap">Runs just before <see cref="StarryMod.OnUpdate"/>. Can be left out if only
    /// <see cref="StarryButton.IsHeld"/> matters.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static StarryButton Add(string text, Action? onTap = null) =>
        ScreenButtons.Add(new StarryButton(text, onTap, OwnerOf(Assembly.GetCallingAssembly())));

    /// <summary>Adds a button that is either on or off.</summary>
    /// <param name="text">What it says. Its place on the screen is also remembered under this text.</param>
    /// <param name="isOn">Whether it starts on.</param>
    /// <param name="onChange">Receives the new state after each tap.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static StarryToggle AddToggle(string text, bool isOn, Action<bool>? onChange = null) =>
        ScreenButtons.Add(new StarryToggle(text, isOn, onChange, OwnerOf(Assembly.GetCallingAssembly())));

    private static LoadedMod? OwnerOf(Assembly caller) => ModManager.Current?.FindMod(caller) ?? LoadedMod.Current;
}

/// <summary>A button made with <see cref="StarryButtons.Add"/>.</summary>
public class StarryButton
{
    private readonly Action? _onTap;
    private string _text;
    private bool _visible = true;

    internal StarryButton(string text, Action? onTap, LoadedMod? owner)
    {
        _text = text;
        _onTap = onTap;
        Owner = owner;
        Key = $"{owner?.Assembly.GetName().Name}/{text}";
    }

    internal LoadedMod? Owner { get; }

    /// <summary>Under which Android remembers the place.</summary>
    internal string Key { get; }

    public string Text
    {
        get => _text;
        set => Change(ref _text, value);
    }

    /// <summary>False hides the button, for example outside levels.</summary>
    public bool Visible
    {
        get => _visible;
        set
        {
            Change(ref _visible, value);
            IsHeld &= value;
        }
    }

    /// <summary>True while a finger is on the button. Sliding off it moves the button and ends this.</summary>
    public bool IsHeld { get; internal set; }

    public void Remove() => ScreenButtons.Remove(this);

    internal virtual void Tap() => _onTap?.Invoke();

    private protected static void Change<T>(ref T field, T value)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            ScreenButtons.HaveChanged = true;
        }
    }
}

/// <summary>A button made with <see cref="StarryButtons.AddToggle"/>.</summary>
public sealed class StarryToggle : StarryButton
{
    private readonly Action<bool>? _onChange;
    private bool _isOn;

    internal StarryToggle(string text, bool isOn, Action<bool>? onChange, LoadedMod? owner) : base(text, null, owner)
    {
        _isOn = isOn;
        _onChange = onChange;
    }

    /// <summary>Setting this doesn't run the mod's own <c>onChange</c>.</summary>
    public bool IsOn
    {
        get => _isOn;
        set => Change(ref _isOn, value);
    }

    internal override void Tap()
    {
        IsOn = !IsOn;
        _onChange?.Invoke(IsOn);
    }
}
