using System.Globalization;
using UnityEngine;

namespace StarryLoader;

/// <summary>Small things that many Fractal Space mods need.</summary>
public static class StarryGame
{
    /// <summary>How loud effects should be, from 0 to 1, with the player's Sound Effects and master volume. Pass it to
    /// <see cref="StarrySound.Play"/>.</summary>
    public static float EffectsVolume => OptionsController.currentSFXVolumeSliderVal * OptionsController.currentMasterVolumeSliderVal;

    /// <summary>Starts a chapter from its beginning, the way the game's chapter list does.</summary>
    /// <param name="chapter">0 is the prologue.</param>
    public static void LoadChapter(int chapter)
    {
        var menu = MenuController.m_instance;
        if (menu == null)
        {
            throw new InvalidOperationException("The game has no menu yet");
        }
        if (chapter is < 0 or > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(chapter), $"There is no chapter {chapter}");
        }

        // Loading alone would leave the menu standing behind the loading bar.
        StarryPage.HideOpen();
        menu.HideUIContext(menu.GetUIContext());
        switch (chapter)
        {
            case 0: menu.LoadChapter0NowFromStart(); break;
            case 1: menu.LoadChapter1NowFromStart(); break;
            case 2: menu.LoadChapter2NowFromStart(); break;
            case 3: menu.LoadChapter3NowFromStart(); break;
            case 4: menu.LoadChapter4NowFromStart(); break;
            case 5: menu.LoadChapter5NowFromStart(); break;
            case 6: menu.LoadChapter6NowFromStart(); break;
        }
    }

    /// <summary>Changes the sky, for example to a material from a <see cref="StarryBundle"/>.</summary>
    public static void SetSky(Material sky)
    {
        RenderSettings.skybox = sky;
        DynamicGI.UpdateEnvironment();
    }

    /// <summary>The colour that the player sees for one of the game's colour names.</summary>
    public static Color ColorOf(ColorPack.ColorPackType color)
    {
        var (r, g, b) = Rgb(color);
        return new Color(r, g, b, 1);
    }

    /// <summary>Reads a colour like <c>#00D9FF</c>, or <c>#00D9FF80</c> with transparency.</summary>
    public static Color ParseColor(string hex)
    {
        var bytes = HexBytes(hex);
        return new Color(bytes[0] / 255f, bytes[1] / 255f, bytes[2] / 255f, bytes[3] / 255f);
    }

    internal static byte[] HexBytes(string hex)
    {
        var digits = hex.StartsWith('#') ? hex[1..] : hex;
        if (digits.Length == 6)
        {
            digits += "FF";
        }
        if (digits.Length != 8 || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _))
        {
            throw new FormatException($"\"{hex}\" isn't a colour like #00D9FF");
        }
        return Convert.FromHexString(digits);
    }

    private static (float R, float G, float B) Rgb(ColorPack.ColorPackType color) => color switch
    {
        ColorPack.ColorPackType.ORANGE => (1, 0.4627f, 0),
        ColorPack.ColorPackType.BLUE => (0.0235f, 0.5922f, 1),
        ColorPack.ColorPackType.GOLD => (1, 0.8431f, 0),
        ColorPack.ColorPackType.PINK => (1, 0.2217f, 0.9313f),
        ColorPack.ColorPackType.BLACK => (0.3098f, 0.3098f, 0.3098f),
        ColorPack.ColorPackType.CYAN => (0, 0.851f, 1),
        ColorPack.ColorPackType.GREEN => (0.3845f, 1, 0.3821f),
        ColorPack.ColorPackType.DARK_CYAN => (0, 0.6722f, 0.7925f),
        ColorPack.ColorPackType.DARK_GREEN => (0, 0.7358f, 0.0833f),
        ColorPack.ColorPackType.RED => (1, 0, 0.0167f),
        ColorPack.ColorPackType.DARK_RED => (0.6431f, 0, 0.0107f),
        ColorPack.ColorPackType.WHITE => (1, 1, 1),
        ColorPack.ColorPackType.DARK_BLUE => (0.1085f, 0.2086f, 1),
        ColorPack.ColorPackType.DARK_YELLOW => (0.7804f, 0.8196f, 0),
        ColorPack.ColorPackType.YELLOW => (0.9647f, 1, 0.3922f),
        ColorPack.ColorPackType.DARK_PURPLE => (0.4415f, 0, 0.6887f),
        ColorPack.ColorPackType.DARK_ORANGE => (0.7453f, 0.3287f, 0),
        ColorPack.ColorPackType.DARK_PINK => (0.8962f, 0, 0.82f),
        ColorPack.ColorPackType.BROWN => (0.7264f, 0.3656f, 0),
        ColorPack.ColorPackType.GRAY => (0.5843f, 0.5843f, 0.5843f),
        ColorPack.ColorPackType.PURPLE => (0.6392f, 0, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(color)),
    };
}
