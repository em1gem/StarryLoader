# Privacy

The StarryLoader app has no internet permission, no accounts, no ads and no tracking. Everything it does happens on your phone.

- **What it reads:** the installed Fractal Space, to make the copy, and the files you choose.
- **What it keeps:** your settings and the key that signs your copy, in its own private storage. Android's backup is turned off for the app.
- **Logs:** they stay on the phone until you copy and share them yourself. The details of an error include your phone model and Android version.

The modded copy is still the game, so it connects to the same services as the original. The only thing StarryLoader takes out is sending scores. Mods run inside the copy and can go online too, so what they send is up to the mod.

The mod kit's scripts talk to your phone over USB. The .NET SDK that they use can download packages from NuGet and has its own [telemetry](https://learn.microsoft.com/dotnet/core/tools/telemetry), which can be turned off.
