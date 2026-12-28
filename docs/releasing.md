# Releasing

## Once: the release key

Android only accepts updates signed with the same key, so this key belongs to StarryLoader for good. Make it on a PC, outside this folder:

```powershell
keytool -genkeypair -keystore "$HOME\starryloader-release.p12" -storetype PKCS12 -alias starryloader -keyalg RSA -keysize 4096 -validity 18250 -dname "CN=StarryLoader"
```

It asks for a password. Keep the file and the password in two places that can't get lost together. Never put them in git, on a build server or inside the app.

## Every release

1. **Check the rules.** Read the pages listed in [Android developer verification](android-verification.md) again and update that page, `docs/install.md` and the steps in the app if they changed.
2. **Raise the version** in `installer/build.gradle.kts` (`versionCode` and `versionName`) and in `runtime/StarryLoader/StarryLoader.csproj`.
3. **Update** [Licences](licences.md) and the texts in the app if a dependency changed.
4. **Test and build:**

   ```powershell
   dotnet test runtime/StarryLoader.Tests
   .\gradlew :patcher:lib:test
   .\gradlew :installer:assembleRelease :modkit:modKitZip
   dotnet build examples/HelloStarry -c Release "-p:GameAssemblies=$HOME\.starryloader\HD\assemblies"
   ```

   The assemblies are the ones that the mod kit's `setup` makes.

5. **Sign.** `apksigner` asks for the password, so that it isn't saved anywhere:

   ```powershell
   $tools = "$env:LOCALAPPDATA\Android\Sdk\build-tools\35.0.0"
   & "$tools\apksigner.bat" sign --ks "$HOME\starryloader-release.p12" --ks-key-alias starryloader --out StarryLoader.apk installer\build\outputs\apk\release\installer-release-unsigned.apk
   & "$tools\apksigner.bat" verify --print-certs StarryLoader.apk
   ```

   The certificate's SHA-256 has to be the same in every release.

6. **Try it on a phone:** install it over the last release, update a copy that has a save and mods, and play. Go through [Testing](testing.md) before a first release or a large change.
7. **Tag and publish.** Tag the commit, then attach `StarryLoader.apk`, `modkit\build\StarryLoader-modkit.zip` and `HelloStarry.dll` from `examples\HelloStarry\bin\Release\net6.0` to the release. Put the certificate's SHA-256 and the files' hashes in the notes:

   ```powershell
   Get-FileHash StarryLoader.apk, modkit\build\StarryLoader-modkit.zip
   ```

Never attach a patched game, game files or generated assemblies.

## If the release key is lost or stolen

Lost: updates are over. Publish under a new package name, and tell players to back up their key in the old app and restore it in the new one.

Stolen: say so on the project page at once. Someone else can then sign an app that Android accepts as an update.

## When the game is updated

Get the new version from Google Play on your own phone. Add its `versionCode` to `GameEdition.kt`, and its Unity version if that changed. Then make a copy, check that scores are still blocked in the log, and play before you release.
