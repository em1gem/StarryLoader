namespace UnityEngine
{
    public class Object : Il2CppSystem.Object
    {
        public Object(IntPtr pointer) : base(pointer) => throw null!;
        public string name { get => throw null!; set => throw null!; }
        public HideFlags hideFlags { set => throw null!; }
        public static void DontDestroyOnLoad(Object target) => throw null!;
        public static void Destroy(Object obj) => throw null!;
        public static void DestroyImmediate(Object obj) => throw null!;
        public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Object => throw null!;
        public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<T> FindObjectsByType<T>(FindObjectsInactive findObjectsInactive, FindObjectsSortMode sortMode) where T : Object => throw null!;
        public static bool operator ==(Object? x, Object? y) => throw null!;
        public static bool operator !=(Object? x, Object? y) => throw null!;
        public override bool Equals(object? other) => throw null!;
        public override int GetHashCode() => throw null!;
    }

    public class GameObject : Object
    {
        public GameObject(IntPtr pointer) : base(pointer) => throw null!;
        public GameObject(string name) : base(IntPtr.Zero) => throw null!;
        public int layer { set => throw null!; }
        public bool activeSelf => throw null!;
        public Transform transform => throw null!;
        public void SetActive(bool value) => throw null!;
        public T GetComponent<T>() => throw null!;
        public T GetComponentInChildren<T>(bool includeInactive) => throw null!;
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<T> GetComponentsInChildren<T>(bool includeInactive) => throw null!;
        public T AddComponent<T>() where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase => throw null!;
    }

    public class Component : Object
    {
        public Component(IntPtr pointer) : base(pointer) => throw null!;
        public GameObject gameObject => throw null!;
        public Transform transform => throw null!;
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

    public class Transform : Component
    {
        public Transform(IntPtr pointer) : base(pointer) => throw null!;
        public Vector3 localPosition { get => throw null!; set => throw null!; }
        public Quaternion localRotation { set => throw null!; }
        public Vector3 localScale { set => throw null!; }
        public int childCount => throw null!;
        public Transform parent => throw null!;
        public Transform GetChild(int index) => throw null!;
        public Transform Find(string n) => throw null!;
        public void SetParent(Transform parent, bool worldPositionStays) => throw null!;
    }

    public class Renderer : Component
    {
        public Renderer(IntPtr pointer) : base(pointer) => throw null!;
        public bool enabled { set => throw null!; }
        public bool receiveShadows { set => throw null!; }
        public Rendering.ShadowCastingMode shadowCastingMode { set => throw null!; }
        public Bounds localBounds { set => throw null!; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Material> sharedMaterials { set => throw null!; }
    }

    public class MeshRenderer : Renderer
    {
        public MeshRenderer(IntPtr pointer) : base(pointer) => throw null!;
    }

    public class SkinnedMeshRenderer : Renderer
    {
        public SkinnedMeshRenderer(IntPtr pointer) : base(pointer) => throw null!;
        public Mesh sharedMesh { set => throw null!; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Transform> bones { set => throw null!; }
    }

    public class MeshFilter : Component
    {
        public MeshFilter(IntPtr pointer) : base(pointer) => throw null!;
        public Mesh sharedMesh { set => throw null!; }
    }

    public class Mesh : Object
    {
        public Mesh(IntPtr pointer) : base(pointer) => throw null!;
        public Mesh() : base(IntPtr.Zero) => throw null!;
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3> vertices { set => throw null!; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3> normals { set => throw null!; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector4> tangents { set => throw null!; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color> colors { set => throw null!; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector2> uv { set => throw null!; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector2> uv2 { set => throw null!; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector2> uv3 { set => throw null!; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector2> uv4 { set => throw null!; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<BoneWeight> boneWeights { set => throw null!; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Matrix4x4> bindposes { set => throw null!; }
        public int subMeshCount { set => throw null!; }
        public Rendering.IndexFormat indexFormat { set => throw null!; }
        public void SetIndices(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<int> indices, MeshTopology topology, int submesh) => throw null!;
        public void RecalculateBounds() => throw null!;
    }

    public class Texture : Object
    {
        public Texture(IntPtr pointer) : base(pointer) => throw null!;
        public FilterMode filterMode { set => throw null!; }
        public TextureWrapMode wrapMode { set => throw null!; }
    }

    public class Texture2D : Texture
    {
        public Texture2D(IntPtr pointer) : base(pointer) => throw null!;
        public Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear) : base(IntPtr.Zero) => throw null!;
        public void LoadRawTextureData(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte> data) => throw null!;
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) => throw null!;
    }

    public class Shader : Object
    {
        public Shader(IntPtr pointer) : base(pointer) => throw null!;
        public bool isSupported => throw null!;
        public static Shader Find(string name) => throw null!;
    }

    public class Material : Object
    {
        public Material(IntPtr pointer) : base(pointer) => throw null!;
        public Material(Shader shader) : base(IntPtr.Zero) => throw null!;
        public int renderQueue { set => throw null!; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStringArray shaderKeywords { set => throw null!; }
        public bool HasProperty(string name) => throw null!;
        public void SetFloat(string name, float value) => throw null!;
        public void SetColor(string name, Color value) => throw null!;
        public void SetTexture(string name, Texture value) => throw null!;
        public void SetTextureScale(string name, Vector2 value) => throw null!;
        public void SetTextureOffset(string name, Vector2 value) => throw null!;
        public void SetOverrideTag(string tag, string val) => throw null!;
    }

    public struct Vector2
    {
        public Vector2(float x, float y) => throw null!;
    }

    public struct Vector3
    {
        public Vector3(float x, float y, float z) => throw null!;
    }

    public struct Vector4
    {
        public Vector4(float x, float y, float z, float w) => throw null!;
    }

    public struct Quaternion
    {
        public Quaternion(float x, float y, float z, float w) => throw null!;
    }

    public struct Color
    {
        public Color(float r, float g, float b, float a) => throw null!;
    }

    public struct Matrix4x4
    {
    }

    public struct BoneWeight
    {
    }

    public struct Bounds
    {
        public Bounds(Vector3 center, Vector3 size) => throw null!;
    }

    public class RenderSettings : Object
    {
        public RenderSettings(IntPtr pointer) : base(pointer) => throw null!;
        public static Material skybox { get => throw null!; set => throw null!; }
    }

    public class DynamicGI : Il2CppSystem.Object
    {
        public DynamicGI(IntPtr pointer) : base(pointer) => throw null!;
        public static void UpdateEnvironment() => throw null!;
    }

    public enum FindObjectsInactive
    {
        Exclude,
        Include,
    }

    public enum FindObjectsSortMode
    {
        None,
    }

    public enum HideFlags
    {
        DontUnloadUnusedAsset = 32,
    }

    public enum MeshTopology
    {
    }

    public enum TextureFormat
    {
    }

    public enum FilterMode
    {
    }

    public enum TextureWrapMode
    {
    }
}

namespace UnityEngine.Rendering
{
    public enum IndexFormat
    {
        UInt32 = 1,
    }

    public enum ShadowCastingMode
    {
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
