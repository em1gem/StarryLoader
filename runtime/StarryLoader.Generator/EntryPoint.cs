using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AsmResolver.DotNet;
using AssetRipper.Primitives;
using Cpp2IL.Core;
using Cpp2IL.Core.Api;
using Cpp2IL.Core.OutputFormats;
using Il2CppInterop.Common;
using Il2CppInterop.Generator;
using Il2CppInterop.Generator.Runners;

namespace StarryLoader.Generator;

/// <summary>Makes the assemblies through which mods reach the game's code, from the player's own copy of the game.</summary>
public static class EntryPoint
{
    /// <summary>Called by the installer's native code, in a process that does nothing else and ends afterwards.</summary>
    /// <returns>0 on success. Exceptions must not reach native code.</returns>
    [UnmanagedCallersOnly]
    public static int Start()
    {
        var directory = (string)AppContext.GetData("StarryLoader.DataDirectory")!;
        return Run(directory, new StreamWriter(Path.Combine(directory, "report")));
    }

    /// <summary>For the PC. The only argument is the folder with the game's files.</summary>
    public static int Main(string[] args) => Run(args[0], Console.Out);

    private static int Run(string directory, TextWriter output)
    {
        using var report = new Report(output);
        try
        {
            Generate(directory, report);
            report.Write("done", "");
            return 0;
        }
        catch (Exception e)
        {
            report.Write("error", e.ToString().ReplaceLineEndings(" | "));
            return 1;
        }
    }

    private static void Generate(string directory, Report report)
    {
        var library = Path.Combine(directory, "libil2cpp.so");
        var metadata = Path.Combine(directory, "global-metadata.dat");
        var unityVersion = UnityVersion.Parse(File.ReadAllText(Path.Combine(directory, "unity-version")).Trim());

        report.Progress(0);
        var assemblies = ReadGame(library, metadata, unityVersion, report);
        // What Cpp2IL knew about the game is no longer needed, and the next step needs the memory.
        GC.Collect();

        report.Progress(45);
        var options = new GeneratorOptions
        {
            Source = assemblies,
            OutputDir = Path.Combine(directory, "assemblies"),
            GameAssemblyPath = library,
            NoXrefCache = true,
        };
        Directory.CreateDirectory(options.OutputDir);
        Il2CppInteropGenerator.Create(options)
            .AddLogger(new StepLogger(report))
            .AddInteropAssemblyGenerator()
            .Run();
    }

    // Not inlined, so that nothing here keeps Cpp2IL's data alive after it returns.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<AssemblyDefinition> ReadGame(string library, string metadata, UnityVersion version, Report report)
    {
        // A folder that never exists: there are no plugins to load.
        Cpp2IlApi.Init(Path.Combine(Path.GetDirectoryName(library)!, "plugins"));
        Cpp2IlApi.ConfigureLib(false);
        Cpp2IlApi.InitializeLibCpp2Il(library, metadata, version);
        report.Progress(15);
        var context = Cpp2IlApi.CurrentAppContext!;
        foreach (var layer in new[] { "attributeanalyzer", "attributeinjector" })
        {
            ProcessingLayerRegistry.GetById(layer).Process(context);
        }
        report.Progress(22);
        var assemblies = new AsmResolverDllOutputFormatEmpty().BuildAssemblies(context);
        Cpp2IlApi.ResetInternalState();
        return assemblies;
    }
}
