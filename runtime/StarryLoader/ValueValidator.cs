namespace StarryLoader;

/// <summary>Keeps a setting's value within limits. See <see cref="Entry{T}.Validator"/>.</summary>
public abstract class ValueValidator<T>
{
    /// <returns>The value itself if it is allowed, or the one to use instead.</returns>
    public abstract T EnsureValid(T value);
}

/// <summary>Allows every value from <see cref="Min"/> to <see cref="Max"/>, and moves others to the nearest of the two.</summary>
public sealed class ValueRange<T> : ValueValidator<T> where T : IComparable<T>
{
    public ValueRange(T min, T max)
    {
        if (min.CompareTo(max) > 0)
        {
            throw new ArgumentException($"{min} is more than {max}.", nameof(min));
        }
        Min = min;
        Max = max;
    }

    public T Min { get; }

    public T Max { get; }

    public override T EnsureValid(T value) => value.CompareTo(Min) < 0 ? Min : value.CompareTo(Max) > 0 ? Max : value;
}
