# Licences

StarryLoader is licensed under [Apache-2.0](../LICENSE).

It is unofficial. Fractal Space belongs to Haze Games, and nothing from the game is included here.

## In the installer app and the copies it makes

| Component | Version | Licence |
|---|---|---|
| [Dobby](https://github.com/jmpews/Dobby) | commit c82d31d | Apache-2.0 |
| [TinySTL](https://github.com/mendsley/tinystl), bundled with Dobby | same | BSD-2-Clause, © 2012-2018 Matthew Endsley |
| LLVM libc++ and libunwind, from the Android NDK | r27c | Apache-2.0 with LLVM exceptions |
| [.NET runtime](https://github.com/dotnet/runtime) (CoreCLR and class libraries), from `Microsoft.NETCore.App.Runtime.android-arm64` | 10.0.16 | MIT, with its own THIRD-PARTY-NOTICES.TXT |
| [ARSCLib](https://github.com/REAndroid/ARSCLib) | 1.4.0 | Apache-2.0 |
| [apksig](https://android.googlesource.com/platform/tools/apksig) | 9.5.3 | Apache-2.0 |
| [Bouncy Castle](https://www.bouncycastle.org) | 1.87 | Bouncy Castle Licence (MIT style) |
| [Kotlin standard library](https://github.com/JetBrains/kotlin) | 2.5.0 | Apache-2.0 |
| [JetBrains annotations](https://github.com/JetBrains/java-annotations) | 13.0 | Apache-2.0 |

The installer has to show these licence texts, and the .NET third-party notices, before the first
release. MIT, BSD-2-Clause and the Bouncy Castle Licence require their notices to travel with the app.

## Only used to build and test

| Component | Licence |
|---|---|
| Gradle and its wrapper, Android Gradle Plugin | Apache-2.0 |
| JUnit | EPL-2.0 |
| .NET SDK | MIT |
