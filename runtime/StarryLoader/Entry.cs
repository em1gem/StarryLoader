using System.Text.Json;
using System.Text.Json.Nodes;

namespace StarryLoader;

/// <summary>A setting whose type isn't known, for code that lists settings.</summary>
public abstract class Entry
{
    private protected Entry(string identifier, string displayName, string? description)
    {
        Identifier = identifier;
        DisplayName = displayName;
        Description = description;
    }

    public string Identifier { get; }

    public string DisplayName { get; }

    public string? Description { get; }

    public abstract Type ValueType { get; }

    public abstract object? BoxedValue { get; set; }

    internal abstract JsonNode? ToJson();
}

/// <summary>A setting, made with <see cref="PreferenceCategory.CreateEntry{T}"/>.</summary>
public sealed class Entry<T> : Entry
{
    private T _value;

    internal Entry(string identifier, string displayName, string? description, T defaultValue, T value)
        : base(identifier, displayName, description)
    {
        DefaultValue = defaultValue;
        _value = value;
    }

    public T DefaultValue { get; }

    public T Value
    {
        get => _value;
        set
        {
            var old = _value;
            if (EqualityComparer<T>.Default.Equals(old, value))
            {
                return;
            }
            _value = value;
            OnEntryValueChanged?.Invoke(old, value);
        }
    }

    /// <summary>Receives the old value and the new one.</summary>
    public event Action<T, T>? OnEntryValueChanged;

    public override Type ValueType => typeof(T);

    public override object? BoxedValue
    {
        get => Value;
        set => Value = (T)value!;
    }

    internal override JsonNode? ToJson() => JsonSerializer.SerializeToNode(Value);
}
