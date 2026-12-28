using System.Globalization;

namespace StarryLoader.Internal;

/// <summary>Turns settings into text for the mod menu, and back.</summary>
internal static class SettingValue
{
    /// <summary>The kind of control that the menu shows.</summary>
    public static string KindOf(Entry entry) => entry.ValueType switch
    {
        var type when type == typeof(bool) => "switch",
        var type when type == typeof(string) => "text",
        { IsEnum: true } => "choice",
        var type when IsWhole(type) => "whole",
        var type when type == typeof(float) || type == typeof(double) || type == typeof(decimal) => "decimal",
        _ => "other",
    };

    public static string ToText(Entry entry) =>
        Convert.ToString(entry.BoxedValue, CultureInfo.InvariantCulture) ?? "";

    /// <returns>False if the text isn't a value of the setting's type.</returns>
    public static bool TryParse(Entry entry, string text, out object? value)
    {
        value = null;
        try
        {
            value = entry.ValueType.IsEnum
                ? Enum.Parse(entry.ValueType, text)
                : Convert.ChangeType(text, entry.ValueType, CultureInfo.InvariantCulture);
            return true;
        }
        catch (Exception e) when (e is FormatException or OverflowException or ArgumentException or InvalidCastException)
        {
            return false;
        }
    }

    private static bool IsWhole(Type type) => Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.UInt64;
}
