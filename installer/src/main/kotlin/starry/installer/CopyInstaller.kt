package starry.installer

import android.content.Context
import java.io.Closeable
import java.io.File

/** One way to install a copy. Closing it before [install] succeeded leaves the phone as it was. */
interface CopyInstaller : Closeable {
    fun add(apk: File)

    /** Returns once Android has installed the copy, or throws a [JobFailure]. */
    fun install()
}

enum class InstallMethod(val title: Int) {
    ANDROID(R.string.method_android),
    SHIZUKU(R.string.method_shizuku),
    ;

    companion object {
        private const val KEY = "installMethod"

        fun chosen(context: Context): InstallMethod =
            entries.find { it.name == Preferences.of(context).getString(KEY, null) } ?: ANDROID

        fun choose(context: Context, method: InstallMethod) =
            Preferences.of(context).edit().putString(KEY, method.name).apply()
    }
}

/** Why a job ended, in words for the player. The exception's own message is for bug reports. */
class JobFailure(
    val userMessage: String,
    details: String = userMessage,
    val help: Help = Help.NONE,
) : Exception(details) {

    enum class Help { NONE, INSTALL_PERMISSION, VERIFICATION }
}
