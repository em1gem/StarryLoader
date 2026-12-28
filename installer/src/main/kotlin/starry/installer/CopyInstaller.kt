package starry.installer

import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.content.pm.PackageInstaller
import java.io.Closeable
import java.io.File

/** One PackageInstaller session. Closing it before [commit] throws the session away. */
class CopyInstaller(private val context: Context, packageName: String, totalBytes: Long) : Closeable {

    private val installer = context.packageManager.packageInstaller
    private var committed = false
    private val session: PackageInstaller.Session

    val sessionId: Int

    init {
        val params = PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL)
        params.setAppPackageName(packageName)
        params.setSize(totalBytes)
        sessionId = installer.createSession(params)
        session = installer.openSession(sessionId)
    }

    fun add(apk: File) {
        session.openWrite(apk.name, 0, apk.length()).use { output ->
            apk.inputStream().use { it.copyTo(output, COPY_BUFFER) }
            session.fsync(output)
        }
    }

    fun commit() {
        val intent = Intent(context, InstallResultReceiver::class.java)
        // Mutable because Android adds the result to the intent.
        val flags = PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_MUTABLE
        committed = true
        session.commit(PendingIntent.getBroadcast(context, sessionId, intent, flags).intentSender)
    }

    override fun close() {
        if (committed) session.close() else session.abandon()
    }

    companion object {
        private const val COPY_BUFFER = 1 shl 20

        /** Removes sessions left behind when the app was killed. */
        fun abandonAll(context: Context) {
            val installer = context.packageManager.packageInstaller
            installer.mySessions.forEach { abandon(context, it.sessionId) }
        }

        fun abandon(context: Context, sessionId: Int) {
            try {
                context.packageManager.packageInstaller.abandonSession(sessionId)
            } catch (_: SecurityException) {
                // Thrown when the session has already ended.
            }
        }
    }
}
