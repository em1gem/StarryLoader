package starry.installer

import android.content.Context
import java.io.File
import starry.patcher.SigningKey

/** The key that signs this phone's copies. Losing it means a copy can no longer be updated in place. */
object PhoneKey {

    // The file is protected by the app's private storage. PKCS12 needs a password, but it adds nothing here.
    private val PASSWORD = "starry".toCharArray()

    fun loadOrCreate(context: Context): SigningKey {
        val file = File(context.filesDir, "signing-key.p12")
        if (file.exists()) return SigningKey.load(file, PASSWORD)
        // Written under another name first, so an interrupted save never leaves a broken key.
        val draft = File(context.filesDir, "signing-key.new")
        val key = SigningKey.generate()
        key.save(draft, PASSWORD)
        check(draft.renameTo(file)) { "Could not save the signing key" }
        return key
    }
}
