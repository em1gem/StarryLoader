using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace StarryLoader.Internal.Bundles;

/// <summary>Turns a bundle's content into objects of the engine.</summary>
internal sealed class BundleBuilder
{
    private const int Transform = 4, MeshRenderer = 23, MeshFilter = 33, SkinnedMeshRenderer = 137, ParticleSystem = 198, ParticleSystemRenderer = 199;
    private const string FallbackShader = "Standard";

    private readonly BundleContent _content;
    private readonly StarryLogger.Instance _logger;
    private readonly Dictionary<long, Object> _built = new();
    private Transform? _shelf;

    public BundleBuilder(BundleContent content, StarryLogger.Instance logger)
    {
        _content = content;
        _logger = logger;
    }

    public Object Get(long id, int classId)
    {
        if (_built.TryGetValue(id, out var built))
        {
            return built;
        }

        built = classId switch
        {
            BundleContent.Mesh => BuildMesh(Prepared<MeshData>(id)),
            BundleContent.Texture => BuildTexture(Prepared<TextureData>(id)),
            BundleContent.Material => BuildMaterial(_content.Read(id)),
            _ => BuildPrefab(id),
        };
        // Otherwise the engine drops it at the next change of scene if nothing uses it at that moment.
        built.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return _built[id] = built;
    }

    private T Prepared<T>(long id) where T : class =>
        _content.Prepared<T>(id, out var problem) ?? throw new NotSupportedException(problem);

    private static Mesh BuildMesh(MeshData data)
    {
        var mesh = new Mesh { name = data.Name };
        if (data.VertexCount > ushort.MaxValue)
        {
            mesh.indexFormat = IndexFormat.UInt32;
        }

        mesh.vertices = Array<float, Vector3>(data.Positions);
        Set<Vector3>(data.Normals, normals => mesh.normals = normals);
        Set<Vector4>(data.Tangents, tangents => mesh.tangents = tangents);
        Set<Color>(data.Colors, colors => mesh.colors = colors);
        Set<Vector2>(data.Uvs[0], uv => mesh.uv = uv);
        Set<Vector2>(data.Uvs[1], uv => mesh.uv2 = uv);
        Set<Vector2>(data.Uvs[2], uv => mesh.uv3 = uv);
        Set<Vector2>(data.Uvs[3], uv => mesh.uv4 = uv);
        if (data.BoneIndices.Length > 0)
        {
            mesh.boneWeights = BoneWeights(data);
            mesh.bindposes = Array<float, Matrix4x4>(data.BindPoses);
        }

        mesh.subMeshCount = data.SubMeshes.Length;
        for (var i = 0; i < data.SubMeshes.Length; i++)
        {
            var (indices, topology) = data.SubMeshes[i];
            mesh.SetIndices(indices, (MeshTopology)topology, i);
        }

        mesh.RecalculateBounds();
        return mesh;
    }

    private static void Set<T>(float[] values, Action<Il2CppStructArray<T>> set) where T : unmanaged
    {
        if (values.Length > 0)
        {
            set(Array<float, T>(values));
        }
    }

    private static Il2CppStructArray<BoneWeight> BoneWeights(MeshData data)
    {
        // Unity's type is four weights and then four bones.
        var weights = new int[data.BoneIndices.Length * 2];
        var asInts = MemoryMarshal.Cast<float, int>(data.BoneWeights);
        for (var i = 0; i < data.BoneIndices.Length; i += 4)
        {
            asInts.Slice(i, 4).CopyTo(weights.AsSpan(i * 2));
            data.BoneIndices.AsSpan(i, 4).CopyTo(weights.AsSpan(i * 2 + 4));
        }

        return Array<int, BoneWeight>(weights);
    }

    private static Il2CppStructArray<TTo> Array<TFrom, TTo>(TFrom[] values) where TFrom : unmanaged where TTo : unmanaged
    {
        var converted = MemoryMarshal.Cast<TFrom, TTo>(values);
        var array = new Il2CppStructArray<TTo>(converted.Length);
        converted.CopyTo(array.AsSpan());
        return array;
    }

    private static Texture2D BuildTexture(TextureData data)
    {
        var texture = new Texture2D(data.Width, data.Height, (TextureFormat)data.Format, data.MipCount, data.IsLinear)
        {
            name = data.Name,
            filterMode = (FilterMode)data.FilterMode,
            wrapMode = (TextureWrapMode)data.WrapMode,
        };
        texture.LoadRawTextureData(Array<byte, byte>(data.Data));
        texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return texture;
    }

    private Material BuildMaterial(Record data)
    {
        var name = data.Text("m_Name");
        var material = new Material(FindShader(name, data.Pointer("m_Shader"))) { name = name };
        var properties = data.Child("m_SavedProperties");
        foreach (var number in properties.Children("m_Floats"))
        {
            material.SetFloat(number.Text("first"), number.Float("second"));
        }

        foreach (var color in properties.Children("m_Colors"))
        {
            var rgba = color.Floats("second", "r", "g", "b", "a");
            material.SetColor(color.Text("first"), new Color(rgba[0], rgba[1], rgba[2], rgba[3]));
        }

        foreach (var slot in properties.Children("m_TexEnvs"))
        {
            SetTexture(material, slot.Text("first"), slot.Child("second"));
        }

        foreach (var tag in data.Children("stringTagMap"))
        {
            material.SetOverrideTag(tag.Text("first"), tag.Text("second"));
        }

        material.shaderKeywords = Keywords(data);
        material.renderQueue = data.Int("m_CustomRenderQueue");
        return material;
    }

    private Shader FindShader(string material, long id)
    {
        var name = _content.ClassOf(id) == BundleContent.Shader ? _content.Read(id).Child("m_ParsedForm").Text("m_Name") : FallbackShader;
        // Not "??", which doesn't see the engine's own kind of null.
        var shader = Shader.Find(name);
        if (shader != null && shader.isSupported)
        {
            return shader;
        }

        _logger.Warning($"The game has no shader {name}, so the material {material} uses {FallbackShader}.");
        shader = Shader.Find(FallbackShader);
        return shader != null ? shader : throw new InvalidOperationException("The game's shaders aren't loaded yet. Load materials in OnSceneWasLoaded or later.");
    }

    private void SetTexture(Material material, string property, Record slot)
    {
        var id = slot.Pointer("m_Texture");
        if (_content.ClassOf(id) != BundleContent.Texture || !material.HasProperty(property))
        {
            return;
        }

        if (_content.Prepared<TextureData>(id, out var problem) == null)
        {
            _logger.Warning($"The material {material.name} goes without its {property}: {problem}");
            return;
        }

        material.SetTexture(property, (Texture2D)Get(id, BundleContent.Texture));
        float[] scale = slot.Floats("m_Scale", "x", "y"), offset = slot.Floats("m_Offset", "x", "y");
        material.SetTextureScale(property, new Vector2(scale[0], scale[1]));
        material.SetTextureOffset(property, new Vector2(offset[0], offset[1]));
    }

    private static string[] Keywords(Record material) =>
        // One text until Unity 2021.1, a list after that.
        material.Has("m_ValidKeywords")
            ? ((List<object>)material["m_ValidKeywords"]).Cast<string>().ToArray()
            : material.Text("m_ShaderKeywords").Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private GameObject BuildPrefab(long id)
    {
        if (_shelf == null)
        {
            // Prefabs in an inactive object stay invisible, while copies of them come out active.
            var shelf = new GameObject("StarryBundle");
            shelf.SetActive(false);
            Object.DontDestroyOnLoad(shelf);
            _shelf = shelf.transform;
        }

        var prefab = new Prefab(this, id);
        prefab.Root.transform.SetParent(_shelf, false);
        return prefab.Root;
    }

    private sealed class Prefab
    {
        private readonly BundleBuilder _builder;
        private readonly BundleContent _content;
        private readonly Dictionary<long, Transform> _transforms = new();
        private readonly Dictionary<long, System.Numerics.Matrix4x4> _places = new();
        private readonly List<(GameObject Target, long Transform, List<long> Components)> _objects = new();
        private readonly SortedDictionary<int, int> _leftOut = new();

        public Prefab(BundleBuilder builder, long id)
        {
            _builder = builder;
            _content = builder._content;
            Root = AddObject(id, null, System.Numerics.Matrix4x4.Identity);
            // Skinned models point to transforms anywhere in the prefab, so all of those come first.
            foreach (var (target, transform, components) in _objects)
            {
                AddComponents(target, transform, components);
            }

            if (_leftOut.Count > 0)
            {
                builder._logger.Warning($"{Root.name} goes without some parts that StarryLoader can't load from bundles: "
                    + string.Join(", ", _leftOut.Select(entry => $"{entry.Value} x {NameOf(entry.Key)}")));
            }
        }

        public GameObject Root { get; }

        private GameObject AddObject(long id, Transform? parent, System.Numerics.Matrix4x4 parentPlace)
        {
            var data = _content.Read(id);
            var components = data.Children("m_Component").Select(entry => entry.Pointer("component")).ToList();
            var transformId = components.First(component => _content.ClassOf(component) == Transform);
            var transformData = _content.Read(transformId);
            float[] position = transformData.Floats("m_LocalPosition", "x", "y", "z"),
                rotation = transformData.Floats("m_LocalRotation", "x", "y", "z", "w"),
                scale = transformData.Floats("m_LocalScale", "x", "y", "z");

            var target = new GameObject(data.Text("m_Name")) { layer = data.Int("m_Layer") };
            target.SetActive(data.Long("m_IsActive") != 0);
            var transform = target.transform;
            if (parent != null)
            {
                transform.SetParent(parent, false);
            }

            transform.localPosition = new Vector3(position[0], position[1], position[2]);
            transform.localRotation = new Quaternion(rotation[0], rotation[1], rotation[2], rotation[3]);
            transform.localScale = new Vector3(scale[0], scale[1], scale[2]);
            var place = System.Numerics.Matrix4x4.CreateScale(scale[0], scale[1], scale[2])
                * System.Numerics.Matrix4x4.CreateFromQuaternion(new(rotation[0], rotation[1], rotation[2], rotation[3]))
                * System.Numerics.Matrix4x4.CreateTranslation(position[0], position[1], position[2])
                * parentPlace;

            _transforms.Add(transformId, transform);
            _places.Add(transformId, place);
            _objects.Add((target, transformId, components));
            foreach (var child in transformData.Children("m_Children"))
            {
                AddObject(_content.Read(child.Target).Pointer("m_GameObject"), transform, place);
            }

            return target;
        }

        private void AddComponents(GameObject target, long transform, List<long> components)
        {
            foreach (var id in components)
            {
                var classId = _content.ClassOf(id);
                switch (classId)
                {
                    case Transform:
                        break;
                    case MeshFilter:
                        if (FindMesh(_content.Read(id), target) is { } mesh)
                        {
                            target.AddComponent<MeshFilter>().sharedMesh = mesh;
                        }

                        break;
                    case MeshRenderer:
                        SetUp(target.AddComponent<MeshRenderer>(), _content.Read(id));
                        break;
                    case SkinnedMeshRenderer:
                        AddSkinned(target, transform, _content.Read(id));
                        break;
                    default:
                        _leftOut[classId] = _leftOut.GetValueOrDefault(classId) + 1;
                        break;
                }
            }
        }

        private void AddSkinned(GameObject target, long transform, Record data)
        {
            if (FindMesh(data, target) is not { } mesh)
            {
                return;
            }

            var renderer = target.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            var bones = data.Children("m_Bones").Select(bone => _transforms.GetValueOrDefault(bone.Target)).ToArray();
            if (bones.Length > 0)
            {
                renderer.bones = new Il2CppReferenceArray<Transform>(bones!);
            }

            if (_places.TryGetValue(data.Pointer("m_RootBone"), out var rootBone))
            {
                renderer.localBounds = Bounds(data.Child("m_AABB"), rootBone, _places[transform]);
            }

            SetUp(renderer, data);
        }

        /// <summary>Bundles give the bounds as seen from the root bone. The game has no function left to set that bone, so they are
        /// converted to how the model itself sees them.</summary>
        private static Bounds Bounds(Record bounds, System.Numerics.Matrix4x4 from, System.Numerics.Matrix4x4 to)
        {
            System.Numerics.Matrix4x4.Invert(to, out var inverse);
            var convert = from * inverse;
            float[] center = bounds.Floats("m_Center", "x", "y", "z"), extent = bounds.Floats("m_Extent", "x", "y", "z");
            System.Numerics.Vector3 min = new(float.MaxValue), max = new(float.MinValue);
            for (var corner = 0; corner < 8; corner++)
            {
                var point = System.Numerics.Vector3.Transform(new System.Numerics.Vector3(
                    center[0] + ((corner & 1) == 0 ? -extent[0] : extent[0]),
                    center[1] + ((corner & 2) == 0 ? -extent[1] : extent[1]),
                    center[2] + ((corner & 4) == 0 ? -extent[2] : extent[2])), convert);
                min = System.Numerics.Vector3.Min(min, point);
                max = System.Numerics.Vector3.Max(max, point);
            }

            var size = max - min;
            var middle = (min + max) / 2;
            return new Bounds(new Vector3(middle.X, middle.Y, middle.Z), new Vector3(size.X, size.Y, size.Z));
        }

        private Mesh? FindMesh(Record data, GameObject target)
        {
            var id = data.Pointer("m_Mesh");
            var problem = "it isn't in the bundle";
            if (_content.ClassOf(id) == BundleContent.Mesh && _content.Prepared<MeshData>(id, out problem) != null)
            {
                return (Mesh)_builder.Get(id, BundleContent.Mesh);
            }

            _builder._logger.Warning($"{target.name} goes without its model: {problem}");
            return null;
        }

        private void SetUp(Renderer renderer, Record data)
        {
            var materials = data.Children("m_Materials")
                .Select(material => _content.ClassOf(material.Target) == BundleContent.Material
                    ? (Material)_builder.Get(material.Target, BundleContent.Material)
                    : null)
                .ToArray();
            renderer.sharedMaterials = new Il2CppReferenceArray<Material>(materials!);
            renderer.enabled = data.Long("m_Enabled") != 0;
            renderer.shadowCastingMode = (ShadowCastingMode)data.Int("m_CastShadows");
            renderer.receiveShadows = data.Long("m_ReceiveShadows") != 0;
        }

        private static string NameOf(int classId) => classId switch
        {
            ParticleSystem => "ParticleSystem",
            ParticleSystemRenderer => "ParticleSystemRenderer",
            20 => "Camera",
            54 => "Rigidbody",
            64 => "MeshCollider",
            65 => "BoxCollider",
            82 => "AudioSource",
            95 => "Animator",
            108 => "Light",
            111 => "Animation",
            114 => "script",
            135 => "SphereCollider",
            136 => "CapsuleCollider",
            _ => $"component type {classId}",
        };
    }
}
