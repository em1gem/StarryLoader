package starry.installer

import android.content.Context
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
import java.util.concurrent.TimeUnit
import java.util.concurrent.TimeoutException
import starry.patcher.CopyKind
import starry.patcher.GamePatcher
import starry.patcher.InstallerApp
import starry.patcher.PatchException
import starry.patcher.SigningKey
import starry.patcher.sha256

/** Makes or updates a copy in the background. Lives as long as the process, so the screen can come and go. */
object InstallJob {

    private const val TAG = "StarryInstaller"
    private const val STEP_TIMEOUT_MINUTES = 5L

    /** What the generator needs besides the space for the copy. */
    private const val GENERATOR_BYTES = 350L shl 20

    private val mainThread = Handler(Looper.getMainLooper())

    @Volatile
    private var cancelled = false

    /** Only touched on the main thread. */
    var state: JobState = JobState.Idle
        private set
    var listener: ((JobState) -> Unit)? = null

    val isRunning get() = state is JobState.Working || state is JobState.NeedsConfirmation

    /** Brings the game's copy up to date, or makes it. [repair] does everything again, even if nothing seems wrong. */
    fun start(context: Context, game: InstalledGame, repair: Boolean = false) {
        if (isRunning) return
        val app = context.applicationContext
        cancelled = false
        state = JobState.Working(listOf(Stage.CHECK), Stage.CHECK, 0)
        listener?.invoke(state)
        Thread({ runToEnd(app, game, repair) }, "install-job").start()
    }

    fun cancel() {
        cancelled = true
        AndroidInstaller.wakeUp()
    }

    /** Forgets how the last job ended. */
    fun clear() {
        if (!isRunning) state = JobState.Idle
    }

    private fun runToEnd(context: Context, game: InstalledGame, repair: Boolean) {
        val workDir = File(context.cacheDir, "job")
        val end = try {
            workDir.deleteRecursively()
            Run(context, game, workDir).execute(repair)
            JobState.Finished(game.copyPackage)
        } catch (e: JobFailure) {
            failed(context, e.userMessage, e, e.help)
        } catch (e: PatchException) {
            failed(context, e.message.orEmpty(), e)
        } catch (e: Exception) {
            failed(context, context.getString(R.string.error_unknown, e.message ?: e.javaClass.simpleName), e)
        } catch (e: OutOfMemoryError) {
            failed(context, context.getString(R.string.error_unknown, "out of memory"), e)
        } finally {
            workDir.deleteRecursively()
        }
        publish(end)
    }

    private fun failed(
        context: Context,
        message: String,
        cause: Throwable,
        help: JobFailure.Help = JobFailure.Help.NONE,
    ): JobState {
        if (cancelled) return JobState.Idle
        Log.e(TAG, message, cause)
        val app = context.packageManager.getPackageInfo(context.packageName, 0).versionName
        val phone = "${Build.MANUFACTURER} ${Build.MODEL}, Android ${Build.VERSION.RELEASE}, ${Build.DISPLAY}"
        return JobState.Failed(message, "$message\nStarryLoader $app\n$phone\n${Log.getStackTraceString(cause)}", help)
    }

    private fun publish(newState: JobState) {
        mainThread.post {
            state = newState
            listener?.invoke(newState)
        }
    }

    private class Run(private val context: Context, private val game: InstalledGame, private val workDir: File) {

        private val steps = Executors.newSingleThreadExecutor()
        private var stages = emptyList<Stage>()

        fun execute(repair: Boolean) {
            try {
                val parts = if (repair) {
                    CopyPart.entries.toSet()
                } else {
                    CopyPart.outdated(context, game, CopyChannel.tryWith(context, game) { it.state() })
                }
                stages = buildList {
                    if (CopyPart.INSTALL in parts) addAll(listOf(Stage.CHECK, Stage.PATCH, Stage.INSTALL))
                    if (CopyPart.ASSEMBLIES in parts) add(Stage.PREPARE)
                }
                if (CopyPart.INSTALL in parts) install()
                val copy = InstalledGame.find(context, game.edition)?.let { CopyChannel.open(context, it) }
                    ?: throw IllegalStateException("The copy can't be reached")
                copy.sendMenuButton()
                if (repair) copy.forgetCrashes()
                // A fresh install has its own.
                if (CopyPart.LOADER in parts && CopyPart.INSTALL !in parts) copy.updateLoader()
                if (CopyPart.ASSEMBLIES in parts) prepareForMods(copy)
            } finally {
                steps.shutdownNow()
            }
        }

        private fun install() {
            val totalBytes = game.apks.sumOf { it.length() }
            val key = step(Stage.CHECK, 0) { checkPhone(totalBytes) }
            val patcher = GamePatcher(game.edition, CopyKind.PLAYER, key, thisApp())
            var done = 0L
            fun percent() = (done * 100 / totalBytes).toInt()
            for (apk in game.apks) {
                step(Stage.CHECK, percent()) { patcher.check(apk) }
                done += apk.length()
            }
            openInstaller(totalBytes).use { installer ->
                done = 0
                for (apk in game.apks) {
                    val patched = File(workDir, apk.name)
                    step(Stage.PATCH, percent()) { patcher.patch(apk, patched) }
                    step(Stage.PATCH, percent()) { installer.add(patched) }
                    patched.delete()
                    done += apk.length()
                }
                enter(Stage.INSTALL, null)
                installer.install()
            }
        }

        private fun openInstaller(totalBytes: Long) = when (InstallMethod.chosen(context)) {
            InstallMethod.ANDROID ->
                AndroidInstaller(context, game.copyPackage, totalBytes) { publish(JobState.NeedsConfirmation(it)) }
            InstallMethod.SHIZUKU -> ShizukuInstaller(context, game.copyPackage, totalBytes)
        }

        private fun checkPhone(totalBytes: Long): SigningKey {
            // The finished copy, plus the largest part twice while it is rewritten and signed.
            val needed = totalBytes + maxOf(2 * game.apks.maxOf { it.length() }, GENERATOR_BYTES)
            val free = context.cacheDir.usableSpace
            if (free < needed) throw JobFailure(context.getString(R.string.error_space, size(needed), size(free)))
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

        private fun prepareForMods(copy: CopyChannel) {
            enter(Stage.PREPARE, 0)
            // Those of another game version would crash the copy if this fails.
            copy.removeAssemblies()
            val assemblies = AssemblyGenerator(context, game, workDir).run({ cancelled }) { enter(Stage.PREPARE, it) }
            step(Stage.PREPARE, 100) { copy.sendAssemblies(assemblies, AssemblyGenerator.source(context, game)) }
        }

        private fun enter(stage: Stage, percent: Int?) {
            if (cancelled) throw JobFailure(context.getString(R.string.cancelled))
            publish(JobState.Working(stages, stage, percent))
        }

        private fun <T> step(stage: Stage, percent: Int, work: () -> T): T {
            enter(stage, percent)
            val task = steps.submit(Callable { work() })
            return try {
                task.get(STEP_TIMEOUT_MINUTES, TimeUnit.MINUTES)
            } catch (_: TimeoutException) {
                task.cancel(true)
                throw JobFailure(context.getString(R.string.error_timeout, context.getString(stage.title)))
            } catch (e: ExecutionException) {
                throw e.cause ?: e
            }
        }

        private fun size(bytes: Long) = Formatter.formatShortFileSize(context, bytes)
    }
}
