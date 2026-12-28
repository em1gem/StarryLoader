namespace StarryLoader.Host;

internal static class Arm64Code
{
    // Dobby overwrites up to four instructions.
    private const int PatchedInstructions = 4;

    /// <summary>Throws if a hook would overwrite whatever follows a very short function.</summary>
    public static unsafe void EnsureHookable(nint function)
    {
        var code = new ReadOnlySpan<uint>((void*)function, PatchedInstructions);
        if (!IsHookable(code))
        {
            throw new NotSupportedException(
                $"The function at 0x{function:X} is too short to patch. Patch one of its callers instead.");
        }
    }

    internal static bool IsHookable(ReadOnlySpan<uint> code)
    {
        for (var i = 0; i < PatchedInstructions - 1; i++)
        {
            if (EndsFunction(code[i]))
            {
                return code[(i + 1)..PatchedInstructions].IndexOfAnyExcept(0u, Nop) < 0;
            }
        }
        return true;
    }

    private const uint Nop = 0xD503201F;

    private static bool EndsFunction(uint instruction) =>
        (instruction & 0xFC000000) == 0x14000000 // b
        || (instruction & 0xFFFFFC1F) == 0xD61F0000 // br
        || (instruction & 0xFFFFFC1F) == 0xD65F0000; // ret
}
