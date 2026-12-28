package starry.installer

import android.content.Context
import android.content.Intent
import android.content.pm.PackageInstaller
import android.content.pm.PackageManager
import android.os.Build
import android.os.Handler
import android.os.Looper
import android.text.format.Formatter
import android.util.Log
import java.io.File
import java.util.concurrent.Callable
import java.util.concurrent.ExecutionException
import java.util.concurrent.Executors
import java.util.concurrent.LinkedBlockingQueue
import java.util.concurrent.TimeUnit
import java.util.concurrent.TimeoutException
import starry.patcher.CopyKind
import starry.patcher.GamePatcher
import starry.patcher.InstallerApp
import starry.patcher.PatchException
import starry.patcher.SigningKey
import starry.patcher.sha256

/** Makes and installs a copy in the background. Lives as long as the process, so the screen can come and go. */
object InstallJob {

    private const val TAG = "StarryInstaller"
    private const val STEP_TIMEOUT_MINUTES = 5L
    private const val VERIFICATION_REASON = "android.content.pm.extra.DEVELOPER_VERIFICATION_FAILURE_REASON"

    private val mainThread = Handler(Looper.getMainLooper())
    private val results = LinkedBlockingQueue<Intent>()

    @Volatile
    private var cancelled = false

    @Volatile
    private var sessionId = -1

    /** Only touched on the main thread. */
    var state: JobState = JobState.Idle
        private set
    var listener: ((JobState) -> Unit)? = null

    val isRunning get() = state is JobState.Working || state is JobState.NeedsConfirmation

    fun start(context: Context, game: InstalledGame) {
        if (isRunning) return
        val app = context.applicationContext
        cancelled = false
        results.clear()
        state = JobState.Working(app.getString(R.string.step_prepare), 0)
        listener?.invoke(state)
        Thread({ runToEnd(app, game) }, "install-job").start()
    }

    fun cancel(context: Context) {
        cancelled = true
        CopyInstaller.abandon(context, sessionId)
        results.offer(Intent())
        publish(JobState.Working(context.getString(R.string.step_cancelling), 0))
    }

    fun onInstallResult(id: Int, result: Intent) {
        if (id == sessionId) results.offer(result) else Log.w(TAG, "Ignored a result for old session $id")
    }

    private fun runToEnd(context: Context, game: InstalledGame) {
        val workDir = File(context.cacheDir, "patched")
        val end = try {
            workDir.deleteRecursively()
            CopyInstaller.abandonAll(context)
            Run(context, game, workDir).execute()
            JobState.Finished(game.copyPackage)
        } catch (e: JobFailure) {
            failed(context, e.userMessage, e, e.needsPermission)
        } catch (e: PatchException) {
            failed(context, e.message.orEmpty(), e)
        } catch (e: Exception) {
            failed(context, context.getString(R.string.error_unknown, e.message ?: e.javaClass.simpleName), e)
        } catch (e: OutOfMemoryError) {
            failed(context, context.getString(R.string.error_unknown, "out of memory"), e)
        } finally {
            workDir.deleteRecursively()
            sessionId = -1
        }
        publish(end)
    }

    private fun failed(context: Context, message: String, cause: Throwable, needsPermission: Boolean = false): JobState {
        if (cancelled) return JobState.Failed(context.getString(R.string.cancelled), "Cancelled in the app")
        Log.e(TAG, message, cause)
        val phone = "${Build.MANUFACTURER} ${Build.MODEL}, Android ${Build.VERSION.RELEASE}, ${Build.DISPLAY}"
        return JobState.Failed(message, "$message\n$phone\n${Log.getStackTraceString(cause)}", needsPermission)
    }

    private fun publish(newState: JobState) {
        mainThread.post {
            state = newState
            listener?.invoke(newState)
        }
    }

    private class JobFailure(val userMessage: String, details: String = userMessage, val needsPermission: Boolean = false) :
        Exception(details)

    private class Run(private val context: Context, private val game: InstalledGame, private val workDir: File) {

        private val steps = Executors.newSingleThreadExecutor()
        private val totalBytes = game.apks.sumOf { it.length() }
        private var doneBytes = 0L

        fun execute() {
            try {
                val key = step(R.string.step_prepare) { prepare() }
                val patcher = GamePatcher(game.edition, CopyKind.PLAYER, key, thisApp())
                game.apks.forEach { apk ->
                    step(R.string.step_check, apk) { patcher.check(apk) }
                    doneBytes += apk.length()
                }
                CopyInstaller(context, game.copyPackage, totalBytes).use { installer ->
                    sessionId = installer.sessionId
                    game.apks.forEach { apk -> patchInto(installer, patcher, apk) }
                    step(R.string.step_waiting) { installer.commit() }
                }
                waitForAndroid()
                InstalledGame.find(context, game.edition)?.let { MenuButtonSwitch.send(context, it) }
            } finally {
                steps.shutdownNow()
            }
        }

        private fun prepare(): SigningKey {
            if (!context.packageManager.canRequestPackageInstalls()) {
                throw JobFailure(context.getString(R.string.error_permission), needsPermission = true)
            }
            // The finished copy, plus the largest part twice while it is rewritten and signed.
            val needed = totalBytes + 2 * game.apks.maxOf { it.length() }
            val free = context.cacheDir.usableSpace
            if (free < needed) {
                throw JobFailure(context.getString(R.string.error_space, size(needed), size(free)))
            }
            val key = PhoneKey.loadOrCreate(context)
            if (game.copy != null && game.copy.signerSha256 != key.certificate.sha256()) {
                throw JobFailure(context.getString(R.string.error_other_key, CopyKind.PLAYER.label(game.edition)))
            }
            return key
        }

        private fun thisApp(): InstallerApp {
            val info = context.packageManager.getPackageInfo(context.packageName, PackageManager.GET_SIGNING_CERTIFICATES)
            return InstallerApp(info.packageName, InstalledCopy(info).signerSha256)
        }

        private fun patchInto(installer: CopyInstaller, patcher: GamePatcher, apk: File) {
            val patched = File(workDir, apk.name)
            step(R.string.step_patch, apk) { patcher.patch(apk, patched) }
            step(R.string.step_transfer, apk) { installer.add(patched) }
            patched.delete()
            doneBytes += apk.length()
        }

        private fun waitForAndroid() {
            while (true) {
                val result = results.poll(STEP_TIMEOUT_MINUTES, TimeUnit.MINUTES)
                if (cancelled) throw JobFailure(context.getString(R.string.cancelled))
                if (result == null) {
                    CopyInstaller.abandon(context, sessionId)
                    throw timedOut(context.getString(R.string.step_waiting))
                }
                when (val status = result.getIntExtra(PackageInstaller.EXTRA_STATUS, PackageInstaller.STATUS_FAILURE)) {
                    PackageInstaller.STATUS_SUCCESS -> return
                    PackageInstaller.STATUS_PENDING_USER_ACTION -> publish(JobState.NeedsConfirmation(promptFrom(result)))
                    else -> throw installFailure(status, result)
                }
            }
        }

        @Suppress("DEPRECATION")
        private fun promptFrom(result: Intent): Intent =
            result.getParcelableExtra(Intent.EXTRA_INTENT) ?: throw JobFailure(
                context.getString(R.string.error_blocked), "Android asked for confirmation without a prompt",
            )

        private fun installFailure(status: Int, result: Intent): JobFailure {
            val message = when {
                result.hasExtra(VERIFICATION_REASON) -> R.string.error_verification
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
            return JobFailure(
                message?.let(context::getString) ?: context.getString(R.string.error_unknown, androidMessage),
                "Install status $status: $androidMessage (verification reason $reason)",
            )
        }

        private fun <T> step(title: Int, apk: File? = null, work: () -> T): T {
            val message = if (apk == null) context.getString(title) else context.getString(title, apk.name)
            if (cancelled) throw JobFailure(context.getString(R.string.cancelled))
            Log.i(TAG, message)
            publish(JobState.Working(message, (doneBytes * 100 / (2 * totalBytes)).toInt()))
            val task = steps.submit(Callable { work() })
            return try {
                task.get(STEP_TIMEOUT_MINUTES, TimeUnit.MINUTES)
            } catch (_: TimeoutException) {
                task.cancel(true)
                throw timedOut(message)
            } catch (e: ExecutionException) {
                throw e.cause ?: e
            }
        }

        private fun timedOut(step: String) = JobFailure(context.getString(R.string.error_timeout, step))

        private fun size(bytes: Long) = Formatter.formatShortFileSize(context, bytes)
    }
}
