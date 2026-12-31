# Installing StarryLoader

> **Don't use `/bug` in the game's Discord for the modded copy.** Report a bug in a mod to the person who made that mod, and a bug in StarryLoader [on GitHub](https://github.com/em1gem/StarryLoader/issues). The game's developers can't fix either.

You need:

- a 64-bit phone with Android 12L or newer
- Fractal Space or Fractal Space HD, installed from Google Play
- about 1.5 GB of free space

## Making the modded copy

1. Download `StarryLoader.apk` from the [Releases page](https://github.com/em1gem/StarryLoader/releases) and open it. Don't get it anywhere else.
2. Android asks whether your browser or file app may install apps. Allow it, then install StarryLoader.
3. Open StarryLoader, choose your edition and tap **Make modded copy**.
4. Android asks the same about StarryLoader. Allow it and try again.
5. Confirm Android's install prompt, and keep the screen open until it says **Ready**. This can take a few minutes.

You now have a second game called "Fractal Space (Starry)" with its own save. The original stays as it was.

## Adding mods

A mod is a `.dll` file. In StarryLoader, open **Mods**, tap **Add a mod file** and choose it. Changes apply when the game restarts.

If a mod has a bug, tell the person who made it. The app shows the name when you add the mod.

Mods made for MelonLoader on PC don't work here.

**Mods are programs.** They can do anything the modded game can, including going online. Only add ones from people you trust.

In the game, the star opens the mod menu. You can drag it, or hide it in the app.

## What is different in the modded copy

- Scores aren't sent to the online leaderboards.
- Google sign-in, cloud saves and things you bought may not work. StarryLoader doesn't get around that. Use the original game for them.

## Updates

- **StarryLoader:** install the new APK over the old one, then tap **Update** if it shows up.
- **The game:** when Google Play updates the original, StarryLoader may say that the version isn't supported yet. Your modded copy keeps working. Wait for a new StarryLoader before you update it.

Uninstalling the modded copy deletes its save. Uninstalling StarryLoader deletes the key that your copy is signed with, and without it the copy can't be updated. Save the key first with **Copy options > Back up signing key**, and don't share that file.

## If something goes wrong

| Problem | What to do |
|---|---|
| The game crashes or doesn't start | **Copy options > Start without mods once**, then turn off the newest mod. After two crashes in a row, mods are turned off for you. |
| Still broken | **Copy options > Repair**. It keeps saves and mods. |
| "Mods could not be prepared" | Close other apps and try again. This step needs a lot of memory. |
| "Made with another key" | Restore your key backup. Without one you have to uninstall the copy, which deletes its save. |
| Android blocks the install because of the developer | See below. |

If the problem goes away when you turn a mod off, it belongs to that mod: send the log to the person who made it. For a problem with StarryLoader itself, open an [issue](https://github.com/em1gem/StarryLoader/issues) with your phone model, Android version and the text from **Log > Copy log**. Read the log before you post it: mods can write anything there.

## If Android asks for a verified developer

Android is starting to block apps whose developer isn't registered with Google. Your copy is made and signed on your own phone, so it never has a registered developer. As of December 2026 this doesn't affect apps installed from a file.

Once it reaches your phone, you can allow such apps:

1. Turn on Developer options. On most phones: tap the build number in **Settings > About phone** seven times.
2. In Developer options, turn on **Allow apps from unverified developers** and follow the checks. The name can differ by brand.
3. Restart the phone, wait 24 hours, and confirm.
4. Try again, and choose **Install anyway** if Android asks.

Android does this to protect people from scams. If someone on the phone or in a chat is telling you to do it, stop.

If you already use Shizuku, you can choose it under **Copy options > Install method** instead.
