namespace UnityEngine
{
    public class Object : Il2CppSystem.Object
    {
        public Object(IntPtr pointer) : base(pointer) => throw null!;
        public static void DontDestroyOnLoad(Object target) => throw null!;
    }

    public class GameObject : Object
    {
        public GameObject(IntPtr pointer) : base(pointer) => throw null!;
        public GameObject(string name) : base(IntPtr.Zero) => throw null!;
        public T AddComponent<T>() where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase => throw null!;
    }

    public class Component : Object
    {
        public Component(IntPtr pointer) : base(pointer) => throw null!;
    }

    public class Behaviour : Component
    {
        public Behaviour(IntPtr pointer) : base(pointer) => throw null!;
    }

    public class MonoBehaviour : Behaviour
    {
        public MonoBehaviour(IntPtr pointer) : base(pointer) => throw null!;
        public Coroutine StartCoroutine(Il2CppSystem.Collections.IEnumerator routine) => throw null!;
        public void StopCoroutine(Coroutine routine) => throw null!;
    }

    public class YieldInstruction : Il2CppSystem.Object
    {
        public YieldInstruction(IntPtr pointer) : base(pointer) => throw null!;
    }

    public class Coroutine : YieldInstruction
    {
        public Coroutine(IntPtr pointer) : base(pointer) => throw null!;
    }

    public class Application : Il2CppSystem.Object
    {
        public Application(IntPtr pointer) : base(pointer) => throw null!;
        public static string version => throw null!;
        public static string unityVersion => throw null!;
    }
}

namespace UnityEngine.SceneManagement
{
    public class SceneManager : Il2CppSystem.Object
    {
        public SceneManager(IntPtr pointer) : base(pointer) => throw null!;
        public static void Internal_SceneLoaded(Scene scene, LoadSceneMode mode) => throw null!;
        public static void Internal_SceneUnloaded(Scene scene) => throw null!;
        public static void Internal_ActiveSceneChanged(Scene previousActiveScene, Scene newActiveScene) => throw null!;
    }

    public struct Scene
    {
        public int buildIndex => throw null!;
        public string name => throw null!;
    }

    public enum LoadSceneMode
    {
        Single,
        Additive,
    }
}
