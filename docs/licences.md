# Licences

StarryLoader is licensed under [Apache-2.0](../LICENSE).

It is unofficial. Fractal Space belongs to Haze Games, and nothing from the game is included here.

## In the installer app, the mod kit and the copies they make

| Component | Version | Licence |
|---|---|---|
| [Dobby](https://github.com/jmpews/Dobby) | commit c82d31d | Apache-2.0 |
| [TinySTL](https://github.com/mendsley/tinystl), bundled with Dobby | same | BSD-2-Clause, © 2012-2018 Matthew Endsley |
| LLVM libc++ and libunwind, from the Android NDK | r27c | Apache-2.0 with LLVM exceptions |
| [.NET runtime](https://github.com/dotnet/runtime) (CoreCLR and class libraries), from `Microsoft.NETCore.App.Runtime.android-arm64` | 10.0.16 | MIT, with its own THIRD-PARTY-NOTICES.TXT |
| [Il2CppInterop](https://github.com/LemonLoader/Il2CppInterop), LemonLoader's fork | commit 6d50211 | LGPL-3.0 |
| [HarmonyX](https://github.com/BepInEx/HarmonyX) | 2.16.1 | MIT |
| [MonoMod](https://github.com/MonoMod/MonoMod) (RuntimeDetour, Core, Utils, Backports, ILHelpers, Iced) | RuntimeDetour 25.3.6 | MIT |
| [Mono.Cecil](https://github.com/jbevain/cecil) | 0.11.6 | MIT |
| [Iced](https://github.com/icedland/iced) | 1.17.0 and 1.21.0 | MIT |
| [Disarm](https://github.com/SamboyCoding/Disarm) | 2022.1.0-master.117 | MIT |
| [AssetRipper.Primitives](https://github.com/AssetRipper/AssetRipper.Primitives) | 3.2.0 | MIT |
| Microsoft.Extensions.Logging.Abstractions | 6.0.1 | MIT |
| [Cpp2IL](https://github.com/SamboyCoding/Cpp2IL) (Cpp2IL.Core, LibCpp2IL, WasmDisassembler, StableNameDotNet) | commit 5dceb92 | MIT |
| [AsmResolver](https://github.com/Washi1337/AsmResolver) | 6.0.1 | MIT |
| [AssetRipper.CIL](https://github.com/AssetRipper/AssetRipper.CIL) | 1.3.2 | MIT |
| [Capstone.NET](https://github.com/AssetRipper/Capstone.NET), AssetRipper's fork, without the native library | 2.3.2 | MIT |
| [Shizuku API](https://github.com/RikkaApps/Shizuku-API) | 13.1.5 | MIT |
| [AndroidX Annotation](https://developer.android.com/jetpack/androidx/releases/annotation), used by the Shizuku API | 1.3.0 | Apache-2.0 |
| [ARSCLib](https://github.com/REAndroid/ARSCLib) | 1.4.0 | Apache-2.0 |
| [apksig](https://android.googlesource.com/platform/tools/apksig) | 9.5.3 | Apache-2.0 |
| [Bouncy Castle](https://www.bouncycastle.org) | 1.87 | Bouncy Castle Licence (MIT style) |
| [Kotlin standard library](https://github.com/JetBrains/kotlin) | 2.5.0 | Apache-2.0 |
| [JetBrains annotations](https://github.com/JetBrains/java-annotations) | 13.0 | Apache-2.0 |

The app shows these licence texts and the .NET third-party notices under "Licences and privacy". They are
in `installer/src/main/assets/licences`. Update them together with this list.

Il2CppInterop is unmodified. It stays in its own DLLs, separate from StarryLoader's, and its source is
the submodule in `third_party/Il2CppInterop`, so anyone can build and swap in their own version. The
app includes the LGPL-3.0 and GPL-3.0 texts.

## Only used to build and test

| Component | Licence |
|---|---|
| Gradle and its wrapper, Android Gradle Plugin | Apache-2.0 |
| JUnit | EPL-2.0 |
| xUnit.net | Apache-2.0 |
| Microsoft.NET.Test.Sdk | MIT |
| .NET SDK | MIT |
| PolySharp | MIT |
