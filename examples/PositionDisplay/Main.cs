using System.Globalization;
using System.Text;
using StarryLoader;
using UnityEngine;

[assembly: StarryInfo(typeof(PositionDisplay.Main), "Position Display", "1.0.0", "StarryLoader")]

namespace PositionDisplay;

/// <summary>Shows where the player is, where they look and how fast they move.</summary>
public class Main : StarryMod
{
    private readonly StringBuilder _text = new();

    private Entry<bool> _showPosition;
    private Entry<bool> _showAngle;
    private Entry<bool> _showSpeed;
    private Entry<int> _decimals;
    private Entry<int> _textSize;
    private Entry<int> _left;
    private Entry<int> _top;

    public override void OnInitializeMod()
    {
        var category = StarryPreferences.CreateCategory("PositionDisplay", "Position Display");
        _showPosition = category.CreateEntry("showPosition", true, "Show position");
        _showAngle = category.CreateEntry("showAngle", true, "Show angle");
        _showSpeed = category.CreateEntry("showSpeed", true, "Show speed", "Along the ground, then up or down");
        _decimals = category.CreateEntry("decimals", 2, "Decimal places", "0 to 5");
        _textSize = category.CreateEntry("textSize", 3, "Text size", "In percent of the screen's height");
        _left = category.CreateEntry("left", 2, "Distance from the left", "In percent of the screen's width");
        _top = category.CreateEntry("top", 20, "Distance from the top", "In percent of the screen's height");
    }

    public override void OnUpdate()
    {
        _text.Clear();
        var controls = Controls.Instance;
        // There is no player in the menu, and none for a moment while a level loads.
        if (controls == null || controls.character == null || controls.gameCameraComp == null)
        {
            return;
        }
        var player = controls.character.transform;
        if (_showPosition.Value)
        {
            AddLine("pos", player.position.x, player.position.y, player.position.z);
        }
        if (_showAngle.Value)
        {
            // The camera tilts up and down, the player turns.
            var angles = player.eulerAngles;
            AddLine("ang", controls.gameCameraComp.transform.eulerAngles.x, angles.y, angles.z);
        }
        if (_showSpeed.Value)
        {
            var velocity = VelocityOf(controls);
            AddLine("vel", MathF.Sqrt(velocity.x * velocity.x + velocity.z * velocity.z), velocity.y);
        }
    }

    public override void OnGUI()
    {
        if (_text.Length == 0)
        {
            return;
        }
        var style = GUI.skin.label;
        var (oldSize, oldColor) = (style.fontSize, GUI.color);
        style.fontSize = Math.Clamp(_textSize.Value, 1, 20) * Screen.height / 100;
        var area = new Rect(_left.Value * Screen.width / 100f, _top.Value * Screen.height / 100f, Screen.width, Screen.height);
        var text = _text.ToString();

        // A dark copy behind the text keeps it readable in bright rooms.
        var offset = Math.Max(1, style.fontSize / 16);
        GUI.color = Color.black;
        GUI.Label(new Rect(area.x + offset, area.y + offset, area.width, area.height), text);
        GUI.color = Color.white;
        GUI.Label(area, text);

        // Every mod draws with the same style.
        (style.fontSize, GUI.color) = (oldSize, oldColor);
    }

    private static Vector3 VelocityOf(Controls controls)
    {
        // Without gravity, the game moves the player's rigidbody instead of the character controller.
        var body = controls.GetRigidbody();
        return body != null && !body.isKinematic ? body.linearVelocity : controls.character.velocity;
    }

    private void AddLine(string name, params float[] values)
    {
        var format = "F" + Math.Clamp(_decimals.Value, 0, 5);
        _text.Append(name).Append(':');
        foreach (var value in values)
        {
            _text.Append(' ').Append(value.ToString(format, CultureInfo.InvariantCulture));
        }
        _text.Append('\n');
    }
}
