using StarryLoader.Internal;

namespace StarryLoader;

/// <summary>An event from <see cref="StarryEvents"/>.</summary>
/// <typeparam name="T">The kind of method that can subscribe.</typeparam>
public abstract class StarryEventBase<T> where T : Delegate
{
    private readonly string _name;

    // Replaced on every change, so that a method can unsubscribe while the event runs.
    private Subscriber[] _subscribers = Array.Empty<Subscriber>();

    private protected StarryEventBase(string name) => _name = name;

    internal bool HasSubscribers => _subscribers.Length > 0;

    /// <summary>Ends by itself when the mod is disabled.</summary>
    /// <param name="action">The method to run.</param>
    /// <param name="priority">Lower numbers run first.</param>
    public void Subscribe(T action, int priority = 0)
    {
        var subscriber = new Subscriber(action, ModManager.Current?.FindMod(action.Method.Module.Assembly), priority);
        _subscribers = _subscribers.Append(subscriber).OrderBy(s => s.Priority).ToArray();
    }

    public void Unsubscribe(T action) => _subscribers = Array.FindAll(_subscribers, s => !s.Action.Equals(action));

    private protected void Run(Action<T> run)
    {
        foreach (var subscriber in _subscribers)
        {
            if (subscriber.Owner is { } owner)
            {
                owner.Run(_name, _ => run(subscriber.Action));
                continue;
            }
            try
            {
                run(subscriber.Action);
            }
            catch (Exception e)
            {
                // Libraries aren't mods, so nothing counts their errors.
                Unsubscribe(subscriber.Action);
                StarryLogger.Write(LogLevel.Error, "StarryLoader", $"{_name} failed in a library and won't run there again: {e}");
            }
        }
    }

    private sealed record Subscriber(T Action, LoadedMod? Owner, int Priority);
}

public sealed class StarryEvent : StarryEventBase<Action>
{
    internal StarryEvent(string name) : base(name)
    {
    }

    internal void Run() => Run(static action => action());
}

public sealed class StarryEvent<T1, T2> : StarryEventBase<Action<T1, T2>>
{
    internal StarryEvent(string name) : base(name)
    {
    }

    internal void Run(T1 first, T2 second) => Run(action => action(first, second));
}
