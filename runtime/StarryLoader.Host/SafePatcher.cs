using System.Collections.Concurrent;
using System.Reflection;
using HarmonyLib;
using HarmonyLib.Public.Patching;
using HarmonyLib.Tools;
using Il2CppInterop.Common;
using MonoMod.Utils;
using StarryLoader.Internal;

namespace StarryLoader.Host;

/// <summary>
/// Adds a try/catch to every patch. Without it, an exception in one mod's patch makes Harmony skip the game's own function
/// and everyone else's patches.
/// </summary>
internal sealed class SafePatcher : MethodPatcher
{
    private const string MessageStart = "Error while running ";
    private const string MessageMiddle = ". Error: ";

    // Harmony only reports the patch's full name, so this finds the mod that it belongs to.
    private static readonly ConcurrentDictionary<string, string> Owners = new();

    private readonly MethodPatcher _patcher;

    private SafePatcher(MethodPatcher patcher) : base(patcher.Original) => _patcher = patcher;

    /// <summary>Runs after Il2CppInterop has offered its patcher, which it only does for the game's functions.</summary>
    public static void Resolve(object? sender, PatchManager.PatcherResolverEventArgs args)
    {
        if (args.MethodPatcher != null)
        {
            args.MethodPatcher = new SafePatcher(args.MethodPatcher);
            return;
        }
        var name = args.Original.FullDescription();
        throw new NotSupportedException(
            Il2CppInteropUtils.GetIl2CppFieldInfoPointerFieldForGeneratedFieldAccessor(args.Original) != null
                ? $"{name} is a field in the game, not a function, so it can't be patched."
                : $"{name} can't be patched on Android. Only the game's own functions can.");
    }

    public static void ReportErrors()
    {
        Logger.ChannelFilter = Logger.LogChannel.Error;
        Logger.MessageReceived += (_, args) =>
        {
            var middle = args.Message.IndexOf(MessageMiddle, StringComparison.Ordinal);
            var patch = args.Message.StartsWith(MessageStart, StringComparison.Ordinal) && middle > 0
                ? args.Message[MessageStart.Length..middle]
                : "";
            ModManager.Current!.ReportPatchError(Owners.GetValueOrDefault(patch, ""), args.Message);
        };
    }

    public override DynamicMethodDefinition PrepareOriginal() => _patcher.PrepareOriginal();

    public override DynamicMethodDefinition CopyOriginal() => _patcher.CopyOriginal();

    public override MethodBase DetourTo(MethodBase replacement)
    {
        var patches = Original.GetPatchInfo();
        if (patches.transpilers.Length + patches.ilmanipulators.Length > 0)
        {
            // Forgets them, so that they don't stop the next mod that patches this function.
            patches.transpilers = [];
            patches.ilmanipulators = [];
            throw new NotSupportedException(
                "Transpilers and IL manipulators can't change the game, because its code isn't .NET code. Use a prefix or postfix.");
        }
        patches.prefixes = Array.ConvertAll(patches.prefixes, Wrap);
        patches.postfixes = Array.ConvertAll(patches.postfixes, Wrap);
        patches.finalizers = Array.ConvertAll(patches.finalizers, Wrap);
        return _patcher.DetourTo(replacement);
    }

    private static Patch Wrap(Patch patch)
    {
        Owners[patch.PatchMethod.FullDescription()] = patch.owner;
        return patch.wrapTryCatch
            ? patch
            : new Patch(patch.PatchMethod, patch.index, patch.owner, patch.priority, patch.before, patch.after, patch.debug,
                wrapTryCatch: true, patch.debugEmitPath);
    }
}
