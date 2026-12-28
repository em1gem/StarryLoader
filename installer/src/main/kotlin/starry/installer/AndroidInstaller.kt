package starry.installer

import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.content.pm.PackageInstaller
import android.util.Log
import java.io.File
import java.util.concurrent.LinkedBlockingQueue
import java.util.concurrent.TimeUnit

/** Installs through Android's PackageInstaller. [confirm] shows Android's prompt. */
class AndroidInstaller(
    private val context: Context,
    packageName: String,
    totalBytes: Long,
    private val confirm: (Intent) -> Unit,
) : CopyInstaller {

    private val installer = context.packageManager.packageInstaller
    private val sessionId: Int
    private val session: PackageInstaller.Session
    private var committed = false

    init {
        if (!context.packageManager.canRequestPackageInstalls()) {
            throw JobFailure(context.getString(R.string.error_permission), help = JobFailure.Help.INSTALL_PERMISSION)
        }
        // Sessions stay behind when the app is killed.
        installer.mySessions.forEach { abandon(it.sessionId) }
        val params = PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL)
        params.setAppPackageName(packageName)
        params.setSize(totalBytes)
        sessionId = installer.createSession(params)
        session = installer.openSession(sessionId)
        results.clear()
        currentSession = sessionId
    }

    override fun add(apk: File) {
        session.openWrite(apk.name, 0, apk.length()).use { output ->
            apk.inputStream().use { it.copyTo(output, COPY_BUFFER) }
            session.fsync(output)
        }
    }

    override fun install() {
        val intent = Intent(context, InstallResultReceiver::class.java)
        // Mutable because Android adds the result to the intent.
        val flags = PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_MUTABLE
        committed = true
        session.commit(PendingIntent.getBroadcast(context, sessionId, intent, flags).intentSender)
        while (true) {
            val result = results.poll(CONFIRM_MINUTES, TimeUnit.MINUTES)
                ?: throw JobFailure(context.getString(R.string.error_timeout, context.getString(R.string.stage_install)))
            when (val status = result.getIntExtra(PackageInstaller.EXTRA_STATUS, PackageInstaller.STATUS_FAILURE)) {
                PackageInstaller.STATUS_SUCCESS -> return
                PackageInstaller.STATUS_PENDING_USER_ACTION -> confirm(promptFrom(result))
                else -> throw failure(status, result)
            }
        }
    }

    override fun close() {
        currentSession = -1
        if (committed) session.close()
        // Does nothing after a finished install.
        abandon(sessionId)
    }

    private fun abandon(id: Int) = try {
        installer.abandonSession(id)
    } catch (_: SecurityException) {
        // Thrown when the session has already ended.
    }

    @Suppress("DEPRECATION")
    private fun promptFrom(result: Intent): Intent = result.getParcelableExtra(Intent.EXTRA_INTENT)
        ?: throw JobFailure(context.getString(R.string.error_blocked), "Android asked for confirmation without a prompt")

    private fun failure(status: Int, result: Intent): JobFailure {
        val unverified = result.hasExtra(VERIFICATION_REASON)
        val message = when {
            unverified -> R.string.error_verification
            status == PackageInstaller.STATUS_FAILURE_ABORTED -> R.string.error_declined
            status == PackageInstaller.STATUS_FAILURE_BLOCKED -> R.string.error_blocked
            status == PackageInstaller.STATUS_FAILURE_CONFLICT -> R.string.error_conflict
            status == PackageInstaller.STATUS_FAILURE_INCOMPATIBLE -> R.string.error_incompatible
            status == PackageInstaller.STATUS_FAILURE_INVALID -> R.string.error_invalid
            status == PackageInstaller.STATUS_FAILURE_STORAGE -> R.string.error_storage
            else -> null
        }
        val androidMessage = result.getStringExtra(PackageInstaller.EXTRA_STATUS_MESSAGE) ?: "no message"
        val reason = result.getIntExtra(VERIFICATION_REASON, -1)
        // Before Android 16 QPR2 a block for verification can't be told apart from other blocks.
        val mayBeVerification = unverified || status == PackageInstaller.STATUS_FAILURE_BLOCKED
        return JobFailure(
            message?.let(context::getString) ?: context.getString(R.string.error_unknown, androidMessage),
            "Install status $status: $androidMessage (verification reason $reason)",
            if (mayBeVerification) JobFailure.Help.VERIFICATION else JobFailure.Help.NONE,
        )
    }

    companion object {
        private const val TAG = "StarryInstaller"
        private const val COPY_BUFFER = 1 shl 20
        private const val CONFIRM_MINUTES = 5L
        private const val VERIFICATION_REASON = "android.content.pm.extra.DEVELOPER_VERIFICATION_FAILURE_REASON"

        private val results = LinkedBlockingQueue<Intent>()

        @Volatile
        private var currentSession = -1

        /** Ends the wait for Android's answer. */
        fun wakeUp() {
            results.offer(Intent())
        }

        fun onResult(sessionId: Int, result: Intent) {
            if (sessionId == currentSession) results.offer(result) else Log.w(TAG, "Ignored a result for old session $sessionId")
        }
    }
}
