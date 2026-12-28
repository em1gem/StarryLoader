package starry.installer

import android.content.Context
import android.net.Uri
import android.os.Bundle
import android.util.Log
import java.io.File
import java.io.InputStream
import starry.patcher.Bootstrap
import starry.patcher.ModFile
import starry.patcher.PatchException
import starry.patcher.sha256

/** A mod in a copy. [info] is null if the file is no StarryLoader mod. */
class InstalledMod(val file: String, val info: ModFile?, val enabled: Boolean, val failed: Boolean) {
    val name get() = info?.name ?: file
}

class CopyState(val native: String?, val managed: String?, val assemblies: String?, val mods: List<InstalledMod>)

/**
 * Talks to an installed copy. Every call may start a process of the copy, so none may run on the main thread. A copy that
 * can't answer throws a RuntimeException.
 */
class CopyChannel private constructor(private val context: Context, game: InstalledGame) {

    private val root = Uri.parse("content://${Bootstrap.channelAuthority(game.copyPackage)}")

    fun state(): CopyState {
        val state = call("state")
        val disabled = state.getStringArray("disabled").orEmpty()
        val failed = state.getStringArray("failed").orEmpty()
        val mods = state.getStringArray("mods").orEmpty().map { file ->
            val info = try {
                ModFile.read(read("mods", file).use { it.readBytes() })
            } catch (_: PatchException) {
                null
            }
            val id = info?.id ?: file.removeSuffix(".dll")
            InstalledMod(file, info, id !in disabled, id in failed || file.removeSuffix(".dll") in failed)
        }
        return CopyState(
            state.getString("native"), state.getString("managed"), state.getString("assemblies"),
            mods.sortedBy { it.name.lowercase() },
        )
    }

    fun sendMenuButton() = call("setMenuButtonHidden", MenuButton.isHidden(context).toString())

    fun setEnabled(mod: InstalledMod, on: Boolean) =
        call("setModEnabled", mod.info?.id ?: mod.file.removeSuffix(".dll"), Bundle().apply { putBoolean("on", on) })

    fun remove(mod: InstalledMod) = call("removeMod", mod.file)

    fun startWithoutMods() = call("startWithoutMods")

    fun forgetCrashes() = call("forgetCrashes")

    /** [replaces] is the older version of the same mod, if there is one. */
    fun addMod(info: ModFile, dll: ByteArray, replaces: InstalledMod?) {
        call("beginTransfer")
        val name = info.id + ".dll"
        send(name, dll.inputStream())
        call("finishMod", name, Bundle().apply { putString("replaces", replaces?.file) })
        val on = replaces?.enabled ?: !info.offByDefault
        setEnabled(InstalledMod(name, info, on, failed = false), on)
    }

    fun updateLoader() {
        call("beginTransfer")
        send("managed.zip", Bootstrap.managedFiles().inputStream())
        call("finishLoader", Bootstrap.managedVersion)
    }

    fun removeAssemblies() = call("removeAssemblies")

    fun sendAssemblies(folder: File, source: String) {
        call("beginTransfer")
        folder.listFiles().orEmpty().forEach { file -> file.inputStream().use { send(file.name, it) } }
        call("finishAssemblies", source)
    }

    fun log(): String = read("log").use { it.bufferedReader().readText() }

    private fun call(method: String, argument: String? = null, extras: Bundle? = null): Bundle =
        checkNotNull(context.contentResolver.call(root, method, argument, extras)) { "The copy did not answer" }

    private fun send(name: String, content: InputStream) {
        val uri = root.buildUpon().appendPath("transfer").appendPath(name).build()
        checkNotNull(context.contentResolver.openOutputStream(uri, "wt")).use { content.copyTo(it, 1 shl 20) }
    }

    private fun read(vararg path: String): InputStream {
        val uri = path.fold(root.buildUpon()) { builder, part -> builder.appendPath(part) }.build()
        return checkNotNull(context.contentResolver.openInputStream(uri))
    }

    companion object {
        private const val TAG = "StarryInstaller"

        /** Null if there is no copy, or if another app has taken its name. */
        fun open(context: Context, game: InstalledGame): CopyChannel? {
            val signer = PhoneKey.loadOrCreate(context).certificate.sha256()
            return if (game.copy?.signerSha256 == signer) CopyChannel(context.applicationContext, game) else null
        }

        /** Runs [action] and returns its result, or null if the copy can't be reached. */
        fun <T> tryWith(context: Context, game: InstalledGame, action: (CopyChannel) -> T): T? = try {
            open(context, game)?.let(action)
        } catch (e: Exception) {
            Log.w(TAG, "${game.copyPackage} can't be reached", e)
            null
        }
    }
}

/** Whether copies show the star that opens the mod menu. The app keeps the choice and passes it on to every copy. */
object MenuButton {
    private const val KEY = "menuButtonHidden"

    fun isHidden(context: Context): Boolean = Preferences.of(context).getBoolean(KEY, false)

    fun setHidden(context: Context, hidden: Boolean) = Preferences.of(context).edit().putBoolean(KEY, hidden).apply()
}
