# StarryLoader

A mod loader for the Android version of Fractal Space. The app makes a modded copy of the game you already have, next to the original. It needs no root and no PC.

This is an unofficial fan project. It comes with no part of the game: you need your own copy from Google Play.

- **Players:** [Install StarryLoader](docs/install.md)
- **Modders:** [Make a mod](docs/from-melonloader.md), [find classes in the game](docs/finding-classes.md) and [add pages to its menu](docs/game-helpers.md)
- **Found a bug?** [Who to tell](docs/install.md#if-something-goes-wrong). Never use `/bug` in the game's Discord for the modded copy.
- [Privacy](docs/privacy.md)
- [Licences](docs/licences.md)

## What it works on

- Android 12L (API 32) or newer, on a 64-bit ARM phone
- Fractal Space 2.713 and Fractal Space HD 2.713, from Google Play

It has only been tried on a Redmi Note 13 Pro with Android 14 so far. Emulators are not supported.

## Building it

You need JDK 17 or later, the .NET 9 SDK, and the Android SDK with NDK 27.2.12479018 and CMake 3.22.1 or later.

```
git clone --recursive https://github.com/em1gem/StarryLoader.git
cd StarryLoader
./gradlew :installer:assembleDebug
./gradlew :modkit:modKit
```

The tests are `./gradlew :patcher:lib:test` and `dotnet test runtime/StarryLoader.Tests`.

| Folder | What is in it |
|---|---|
| `installer` | The app |
| `patcher` | Makes and signs the copy, on the phone and on a PC |
| `bootstrap` | Starts .NET inside the copy, and draws the mod menu |
| `runtime` | The loader and its API, and the generator for the game's assemblies |
| `modkit` | The scripts and the project template for modders |

## Licence

[Apache-2.0](LICENSE). Other people's work in it is listed under [Licences](docs/licences.md).
