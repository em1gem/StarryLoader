using System.Collections;
using Il2CppInterop.Runtime.Injection;

namespace StarryLoader.Internal;

/// <summary>Lets Unity run a C# iterator as one of its own coroutines.</summary>
internal sealed class RoutineWrapper : Il2CppSystem.Object
{
    private readonly IEnumerator _routine = null!;
    private readonly LoadedMod? _owner;

    public RoutineWrapper(IntPtr pointer) : base(pointer)
    {
    }

    public RoutineWrapper(IEnumerator routine, LoadedMod? owner) : base(ClassInjector.DerivedConstructorPointer<RoutineWrapper>())
    {
        ClassInjector.DerivedConstructorBody(this);
        _routine = routine;
        _owner = owner;
    }

    public Il2CppSystem.Object? Current => _routine.Current switch
    {
        null => null,
        IEnumerator nested => new RoutineWrapper(nested, _owner),
        Il2CppSystem.Object instruction => instruction,
        // MoveNext has already refused everything else.
        _ => null,
    };

    public bool MoveNext()
    {
        if (_owner is { IsRunning: false })
        {
            return false;
        }
        try
        {
            if (!_routine.MoveNext())
            {
                return false;
            }
            if (_routine.Current is null or IEnumerator or Il2CppSystem.Object)
            {
                return true;
            }
            throw new NotSupportedException($"A coroutine can't yield a {_routine.Current.GetType()}.");
        }
        catch (Exception e)
        {
            if (_owner == null)
            {
                StarryLogger.Write(LogLevel.Error, "StarryLoader", $"A coroutine failed: {e}");
            }
            else
            {
                _owner.ReportError($"A coroutine failed: {e}");
            }
            return false;
        }
    }

    public void Reset() => _routine.Reset();
}
