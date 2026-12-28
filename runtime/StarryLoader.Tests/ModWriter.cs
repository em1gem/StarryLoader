using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace StarryLoader.Tests;

/// <summary>Writes small mods to disk. Every test needs new ones, because the runtime never unloads an assembly.</summary>
internal static class ModWriter
{
    public static string NewId(string name) => $"{name}_{Guid.NewGuid():N}";

    public static void Write(string directory, string id, params (Type Attribute, object Argument)[] attributes)
    {
        using var assembly = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition(id, new Version(1, 0)), id, ModuleKind.Dll);
        var module = assembly.MainModule;
        var mod = new TypeDefinition(id, "Main", Mono.Cecil.TypeAttributes.Public | Mono.Cecil.TypeAttributes.Class, module.ImportReference(typeof(StarryMod)));
        var constructor = new MethodDefinition(".ctor",
            Mono.Cecil.MethodAttributes.Public | Mono.Cecil.MethodAttributes.HideBySig | Mono.Cecil.MethodAttributes.SpecialName
            | Mono.Cecil.MethodAttributes.RTSpecialName,
            module.TypeSystem.Void);
        var code = constructor.Body.GetILProcessor();
        code.Emit(OpCodes.Ldarg_0);
        code.Emit(OpCodes.Call, module.ImportReference(
            typeof(StarryMod).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, Type.EmptyTypes)));
        code.Emit(OpCodes.Ret);
        mod.Methods.Add(constructor);
        module.Types.Add(mod);

        var text = module.TypeSystem.String;
        var info = new CustomAttribute(module.ImportReference(typeof(StarryInfoAttribute).GetConstructors()[0]));
        info.ConstructorArguments.Add(new CustomAttributeArgument(module.ImportReference(typeof(Type)), mod));
        foreach (var argument in new[] { id.Split('_')[0], "1.0.0", "Tester" })
        {
            info.ConstructorArguments.Add(new CustomAttributeArgument(text, argument));
        }
        assembly.CustomAttributes.Add(info);
        foreach (var (type, argument) in attributes)
        {
            var attribute = new CustomAttribute(module.ImportReference(type.GetConstructors()[0]));
            attribute.ConstructorArguments.Add(argument switch
            {
                string[] texts => new CustomAttributeArgument(new ArrayType(text), Array.ConvertAll(texts, t => new CustomAttributeArgument(text, t))),
                int number => new CustomAttributeArgument(module.TypeSystem.Int32, number),
                _ => new CustomAttributeArgument(text, argument),
            });
            assembly.CustomAttributes.Add(attribute);
        }
        assembly.Write(Path.Combine(directory, id + ".dll"));
    }
}
