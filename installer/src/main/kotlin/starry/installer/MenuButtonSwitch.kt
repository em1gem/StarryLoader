package starry.installer

import android.content.Context
import android.net.Uri
import android.util.Log
import starry.patcher.Bootstrap
import starry.patcher.sha256

/** Whether copies show the button that opens the mod menu. The app keeps the choice and passes it on to every copy. */
object MenuButtonSwitch {

    private const val TAG = "StarryInstaller"
    private const val KEY = "menuButtonHidden"

    fun isHidden(context: Context): Boolean = preferences(context).getBoolean(KEY, false)

    fun setHidden(context: Context, hidden: Boolean) = preferences(context).edit().putBoolean(KEY, hidden).apply()

    /**
     * Tells one copy. This starts a process of the copy, so it must not run on the main thread. Returns false if the copy
     * can't be reached, which is normal for copies made before the setting existed.
     */
    fun send(context: Context, game: InstalledGame): Boolean {
        val copy = game.copy ?: return false
        // Another app could have taken the copy's name.
        if (copy.signerSha256 != PhoneKey.loadOrCreate(context).certificate.sha256()) return false
        val uri = Uri.parse("content://${Bootstrap.settingsAuthority(game.copyPackage)}")
        return try {
            context.contentResolver.call(uri, "setMenuButtonHidden", isHidden(context).toString(), null) != null
        } catch (e: RuntimeException) {
            // Whatever goes wrong inside the copy arrives here as an exception of the same type.
            Log.w(TAG, "${game.copyPackage} did not take the setting", e)
            false
        }
    }

    private fun preferences(context: Context) = context.getSharedPreferences("settings", Context.MODE_PRIVATE)
}
