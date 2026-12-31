# Menus and game helpers (from 0.2.0)

## Your own page in the game's menu

```csharp
private StarryPage _page;

public override void OnSceneWasInitialized(int buildIndex, string sceneName)
{
    // The menu normally stays for the whole game, so this runs once.
    if (!StarryUI.IsReady || _page is { Exists: true })
    {
        return;
    }
    _page = StarryUI.AddPage("My mod");
    _page.AddToggle("Low gravity", false, on => LoggerInstance.Msg(on));
    _page.AddSlider("Speed", 0.5f, value => LoggerInstance.Msg(value));
    _page.AddChoice("Colour", new[] { "Blue", "Orange" }, 0, number => LoggerInstance.Msg(number));
    _page.AddInput("Your name", "", text => LoggerInstance.Msg(text));
    _page.AddButton("Reset", () => LoggerInstance.Msg("reset"));
    StarryUI.AddMenuButton("My mod", _page.Show);
}
```

- A page has room for 12 controls, in two columns. For places of your own, use the methods of `StarryUI` with `_page.Transform`.
- `AddMenuButton` puts a button on the **Mods** page, which opens from the main menu and the pause menu. The page scrolls, so there is room for every mod. The button can open a page or do something right away. In 0.2.0 it went straight into the main menu.
- Back on your page returns to the **Mods** page. `_page.Hide()` closes both.
- The game only draws its menu in the main menu and while paused. For buttons during play, use `StarryButtons`.
- The controls are the game's own `UIButton`, `UIToggle`, `UISlider`, `UILabel` and `UIInput`, so you can change them further.
- They disappear if the mod is turned off.
- For plain settings you don't need any of this: `StarryPreferences` shows them in the mod menu.

## Coming from Books and Fractals

| Books and Fractals | StarryLoader |
|---|---|
| `GetChildrenOfObject`, `GetChildWithName`, `GetChildOnPath` | `GetChildren()`, `GetChild("path")` |
| `FindObjectsWithName`, `FindGameObjectByName` | `StarryObjects.FindAll`, `StarryObjects.Find` |
| `DeleteAllChildren`, `EnableAllChildren`, `DisableAllChildren` | `DestroyChildren()`, `SetChildrenActive(true)` |
| `RemoveComponent<T>` | same, and `GetOrAddComponent<T>()` |
| `ChangeTextForButton` | `StarryUI.SetText` |
| `HexToRGB`, `ColorPackToColor` | `StarryGame.ParseColor`, `StarryGame.ColorOf` |
| `AssignToSFX` | `sound.Play(StarryGame.EffectsVolume)` |
| `SafeLoad` | `StarryGame.LoadChapter`, with the chapter's number and not the scene's |
| `ChangeSkybox` | `StarryGame.SetSky` |
| `AssetLoader` | `StarryBundle` |
| `ReferenceSearcher` | `Controls.Instance`, `GunController.Instance`, `MenuController.m_instance`, `InGameUIManager.Instance` |
| `DisableSteamworks` | not needed, online scores are blocked |

Many of these helpers follow [Books and Fractals](https://github.com/sangoodman/BooksAndFractals) by sangoodman. The code here is new.
