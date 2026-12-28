namespace StarryLoader.Internal;

internal static class LoadOrder
{
    /// <summary>Sorts by priority, then by name, but always puts the mods that another one needs in front of it.</summary>
    public static IReadOnlyList<ModHeader> Sort(IEnumerable<ModHeader> mods)
    {
        var wanted = mods.OrderBy(mod => mod.Priority).ThenBy(mod => mod.Id, StringComparer.OrdinalIgnoreCase).ToList();
        var byId = wanted.ToLookup(mod => mod.Id);
        var sorted = new List<ModHeader>();
        var visited = new HashSet<ModHeader>();
        foreach (var mod in wanted)
        {
            Add(mod);
        }
        return sorted;

        void Add(ModHeader mod)
        {
            // Also ends the search when two mods need each other.
            if (!visited.Add(mod))
            {
                return;
            }
            foreach (var needed in mod.Dependencies.Concat(mod.OptionalDependencies).SelectMany(id => byId[id]))
            {
                Add(needed);
            }
            sorted.Add(mod);
        }
    }
}
