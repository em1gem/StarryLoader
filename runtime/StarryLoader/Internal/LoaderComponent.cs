using System.Collections;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace StarryLoader.Internal;

/// <summary>Lives on an object that is never destroyed. Unity finds these methods by name.</summary>
internal sealed class LoaderComponent : MonoBehaviour
{
    public LoaderComponent(IntPtr pointer) : base(pointer)
    {
    }

    public void Update() => UnityEvents.Update();

    public void FixedUpdate() => UnityEvents.FixedUpdate();

    public void LateUpdate() => UnityEvents.LateUpdate();

    public void OnApplicationPause(bool paused) => UnityEvents.Pause(paused);

    public void OnApplicationQuit() => UnityEvents.Quit();

    [HideFromIl2Cpp]
    public object StartRoutine(IEnumerator routine, LoadedMod? owner) =>
        StartCoroutine(new Il2CppSystem.Collections.IEnumerator(new RoutineWrapper(routine, owner).Pointer));

    [HideFromIl2Cpp]
    public void StopRoutine(object token) => StopCoroutine((Coroutine)token);
}

internal sealed class GuiComponent : MonoBehaviour
{
    public GuiComponent(IntPtr pointer) : base(pointer)
    {
    }

    public void OnGUI() => UnityEvents.Gui();
}
