package starry.installer

import android.content.Context
import java.io.File
import starry.patcher.SigningKey

/** The key that signs this phone's copies. Losing it means a copy can no longer be updated in place. */
object PhoneKey {

    // The file is protected by the app's private storage. PKCS12 needs a password, but it adds nothing here.
    private val PASSWORD = "starry".toCharArray()

    @Synchronized
    fun loadOrCreate(context: Context): SigningKey {
        val file = file(context)
        return if (file.exists()) SigningKey.load(file, PASSWORD) else SigningKey.generate().also { save(context, it) }
    }

    /** Replaces the key. Copies signed with the old one can't be updated any more. */
    @Synchronized
    fun save(context: Context, key: SigningKey) {
        // Written under another name first, so an interrupted save never leaves a broken key.
        val draft = File(context.filesDir, "signing-key.new")
        key.save(draft, PASSWORD)
        check(draft.renameTo(file(context))) { "Could not save the signing key" }
    }

    private fun file(context: Context) = File(context.filesDir, "signing-key.p12")
}
