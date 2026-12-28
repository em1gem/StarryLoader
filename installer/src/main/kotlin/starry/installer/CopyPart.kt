package starry.installer

import android.content.Context
import starry.patcher.Bootstrap

/** The parts of a copy that can be out of date by themselves. Only the first one needs an install. */
enum class CopyPart {
    INSTALL, LOADER, ASSEMBLIES;

    companion object {
        /** What has to be made again. [state] is null if the copy can't be reached. */
        fun outdated(context: Context, game: InstalledGame, state: CopyState?): Set<CopyPart> {
            if (game.copy?.versionCode != game.versionCode || state?.native != Bootstrap.nativeVersion) return entries.toSet()
            return buildSet {
                if (state.managed != Bootstrap.managedVersion) add(LOADER)
                if (state.assemblies != AssemblyGenerator.source(context, game)) add(ASSEMBLIES)
            }
        }
    }
}
