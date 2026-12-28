package starry.installer

import android.app.ActivityManager
import android.content.ComponentName
import android.content.Context
import android.content.Intent
import android.content.ServiceConnection
import android.os.IBinder
import java.io.File
import java.io.InputStream
import java.util.concurrent.TimeUnit
import java.util.zip.ZipFile
import java.util.zip.ZipInputStream
import starry.patcher.Bootstrap
import starry.patcher.sha256Hex

/** Makes the assemblies that mods need from the game on this phone. [workDir] is only used while this runs. */
class AssemblyGenerator(private val context: Context, private val game: InstalledGame, private val workDir: File) {

    @Volatile
    private var ended = false

    private val connection = object : ServiceConnection {
        override fun onServiceConnected(name: ComponentName, binder: IBinder) = Unit

        override fun onServiceDisconnected(name: ComponentName) {
            ended = true
        }
    }

    /** Returns the folder with the assemblies. */
    fun run(isCancelled: () -> Boolean, onProgress: (Int) -> Unit): File {
        prepare()
        val intent = Intent(context, GeneratorService::class.java).putExtra(GeneratorService.FOLDER, workDir.path)
        // Important, so that Android counts the process as part of the app on screen.
        context.bindService(intent, connection, Context.BIND_AUTO_CREATE or Context.BIND_IMPORTANT)
        try {
            follow(isCancelled, onProgress)
        } finally {
            context.unbindService(connection)
        }
        return File(workDir, "assemblies")
    }

    private fun prepare() {
        val inputs = mapOf(
            "lib/arm64-v8a/libil2cpp.so" to "libil2cpp.so",
            "assets/bin/Data/Managed/Metadata/global-metadata.dat" to "global-metadata.dat",
        ).toMutableMap()
        workDir.mkdirs()
        for (apk in game.apks) {
            ZipFile(apk).use { zip ->
                inputs.entries.removeAll { (path, name) ->
                    val entry = zip.getEntry(path) ?: return@removeAll false
                    zip.getInputStream(entry).use { input ->
                        File(workDir, name).outputStream().use { input.copyTo(it) }
                    }
                    true
                }
            }
        }
        check(inputs.isEmpty()) { "The game has no ${inputs.keys}" }
        File(workDir, "unity-version").writeText(game.edition.unityVersion)
        val managed = File(workDir, "managed").apply { mkdirs() }
        unzip(Bootstrap.managedFiles().inputStream(), managed)
        // Last, because its versions of shared libraries are the ones the generator was built with.
        unzip(context.assets.open(PROGRAM), managed)
    }

    private fun unzip(input: InputStream, folder: File) = ZipInputStream(input).use { zip ->
        generateSequence { zip.nextEntry }.forEach { entry ->
            File(folder, File(entry.name).name).outputStream().use { zip.copyTo(it) }
        }
    }

    private fun follow(isCancelled: () -> Boolean, onProgress: (Int) -> Unit) {
        val report = File(workDir, "report")
        val deadline = System.nanoTime() + TimeUnit.MINUTES.toNanos(MAX_MINUTES)
        while (true) {
            val hasEnded = ended
            val line = if (report.exists()) report.readLines().lastOrNull().orEmpty() else ""
            val text = line.substringAfter(' ', "")
            when (line.substringBefore(' ')) {
                "done" -> return
                "progress" -> text.toIntOrNull()?.let(onProgress)
                "error" -> throw if ("OutOfMemory" in text) outOfMemory(text) else IllegalStateException(text)
            }
            if (isCancelled()) throw JobFailure(context.getString(R.string.cancelled))
            if (hasEnded) throw processEnded(line)
            if (System.nanoTime() > deadline) {
                throw JobFailure(context.getString(R.string.error_timeout, context.getString(R.string.stage_prepare)))
            }
            Thread.sleep(300)
        }
    }

    private fun processEnded(lastLine: String): JobFailure {
        val exit = context.getSystemService(ActivityManager::class.java)
            .getHistoricalProcessExitReasons(null, 0, 5).firstOrNull { it.processName.endsWith(":generator") }
        return outOfMemory("The generator ended at \"$lastLine\": $exit")
    }

    private fun outOfMemory(details: String) = JobFailure(context.getString(R.string.error_generator), details)

    companion object {
        private const val PROGRAM = "generator.zip"
        private const val MAX_MINUTES = 10L

        private var program: String? = null

        /** Names what the assemblies are made from. They have to be made again when it changes. */
        @Synchronized
        fun source(context: Context, game: InstalledGame): String {
            val version = program ?: sha256Hex(context.assets.open(PROGRAM).use { it.readBytes() }).also { program = it }
            return "${game.versionCode} $version"
        }
    }
}
