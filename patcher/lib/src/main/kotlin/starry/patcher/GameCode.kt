package starry.patcher

import java.io.File
import java.util.zip.ZipFile

/** The game's files that the assemblies for mods are generated from. */
object GameCode {

    private val FILES = mapOf(
        "lib/arm64-v8a/libil2cpp.so" to "libil2cpp.so",
        "assets/bin/Data/Managed/Metadata/global-metadata.dat" to "global-metadata.dat",
    )

    fun extract(apks: List<File>, edition: GameEdition, folder: File) {
        folder.mkdirs()
        val missing = FILES.toMutableMap()
        for (apk in apks) {
            ZipFile(apk).use { zip ->
                missing.entries.removeAll { (path, name) ->
                    val entry = zip.getEntry(path) ?: return@removeAll false
                    zip.getInputStream(entry).use { input ->
                        File(folder, name).outputStream().use { input.copyTo(it) }
                    }
                    true
                }
            }
        }
        if (missing.isNotEmpty()) throw PatchException("The game has no ${missing.keys.joinToString()}.")
        File(folder, "unity-version").writeText(edition.unityVersion)
    }
}
