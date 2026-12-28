using UnityEngine;
using Object = UnityEngine.Object;

namespace StarryLoader;

/// <summary>Finds and changes objects in the scene, including inactive ones, which Unity's own <c>GameObject.Find</c> misses.</summary>
public static class StarryObjects
{
    /// <summary>The first object with this name, or null. This searches the whole scene, so keep the result.</summary>
    public static GameObject? Find(string name) => All(name).FirstOrDefault();

    /// <summary>All objects with this name.</summary>
    public static List<GameObject> FindAll(string name) => All(name).ToList();

    /// <summary>The objects directly below this one.</summary>
    public static List<GameObject> GetChildren(this GameObject parent)
    {
        var transform = parent.transform;
        return Enumerable.Range(0, transform.childCount).Select(index => transform.GetChild(index).gameObject).ToList();
    }

    /// <summary>The object at a path below this one, or null.</summary>
    /// <param name="path">For example <c>Holder/Main</c>. <c>..</c> goes up.</param>
    public static GameObject? GetChild(this GameObject parent, string path)
    {
        var place = parent.transform;
        foreach (var step in path.Split('/'))
        {
            place = step == ".." ? place.parent : place.Find(step);
            if (place == null)
            {
                return null;
            }
        }
        return place.gameObject;
    }

    public static void DestroyChildren(this GameObject parent)
    {
        foreach (var child in parent.GetChildren())
        {
            Object.Destroy(child);
        }
    }

    public static void SetChildrenActive(this GameObject parent, bool active)
    {
        foreach (var child in parent.GetChildren())
        {
            child.SetActive(active);
        }
    }

    public static T GetOrAddComponent<T>(this GameObject target) where T : Component
    {
        var component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    /// <returns>False if there was none.</returns>
    public static bool RemoveComponent<T>(this GameObject target) where T : Component
    {
        var component = target.GetComponent<T>();
        if (component == null)
        {
            return false;
        }
        Object.Destroy(component);
        return true;
    }

    private static IEnumerable<GameObject> All(string name) =>
        Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(target => target.name == name);
}
