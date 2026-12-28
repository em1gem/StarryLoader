package starry.installer

import android.os.ParcelFileDescriptor
import java.io.OutputStream
import java.util.concurrent.TimeUnit
import kotlin.system.exitProcess

/** Runs in a process that Shizuku starts, with the rights of ADB. It can only install packages. */
class ShellInstaller : IShellInstaller.Stub() {

    override fun create(packageName: String, totalBytes: Long): Int {
        val answer = pm("install-create", "-r", "--pkg", packageName, "-S", "$totalBytes")
        return SESSION.find(answer)?.groupValues?.get(1)?.toInt() ?: throw IllegalStateException(answer)
    }

    override fun write(session: Int, name: String, size: Long, apk: ParcelFileDescriptor) {
        pm("install-write", "-S", "$size", "$session", name, "-") { output ->
            ParcelFileDescriptor.AutoCloseInputStream(apk).use { it.copyTo(output, 1 shl 20) }
        }
    }

    override fun commit(session: Int) {
        pm("install-commit", "$session")
    }

    override fun abandon(session: Int) {
        pm("install-abandon", "$session")
    }

    override fun destroy() = exitProcess(0)

    private fun pm(vararg arguments: String, input: (OutputStream) -> Unit = {}): String {
        val process = ProcessBuilder("pm", *arguments).redirectErrorStream(true).start()
        process.outputStream.use(input)
        val answer = process.inputStream.bufferedReader().readText().trim()
        check(process.waitFor(1, TimeUnit.MINUTES) && process.exitValue() == 0) { answer }
        return answer
    }

    private companion object {
        val SESSION = Regex("\\[(\\d+)]")
    }
}
