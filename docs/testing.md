# Testing a release

For someone with their own phone and their own copy of the game. Use only the [install guide](install.md), without asking for help: a step that isn't clear is a result too.

Write down first: phone model, Android version, free space, memory, edition of the game.

## Player

- [ ] StarryLoader installs from the APK
- [ ] It finds the game and makes a copy. How long did it take?
- [ ] The original still opens and has its save
- [ ] The copy opens, and a level can be played for ten minutes
- [ ] The star opens the mod menu, can be dragged, and can be hidden in the app
- [ ] Hello Starry (`HelloStarry.dll`, next to the APK on the Releases page) can be added, turned on, turned off and removed
- [ ] **Log** shows the last start, and says that online scores are blocked
- [ ] **Start without mods once** works
- [ ] **Repair** keeps the save and the mods
- [ ] The signing key can be backed up
- [ ] Cancelling a repair halfway leaves the copy working
- [ ] The copy can be uninstalled, and the original is still fine

## Modder

On Windows, Linux or macOS, with only [Coming from MelonLoader](from-melonloader.md):

- [ ] `setup` finds the phone and makes the Starry Dev copy
- [ ] `new` and `deploy` get a mod running
- [ ] The template shows up in Visual Studio (Windows)
- [ ] `log` and `safe` work

Report what happened with the log and the details from the error screen. Don't send your signing key or any game files.
