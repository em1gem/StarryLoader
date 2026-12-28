package starry.installer

import android.app.Service
import android.content.Intent
import android.os.Binder
import android.os.IBinder
import android.os.Process
import java.io.File

/**
 * Runs the .NET program that makes the game assemblies. It needs a process of its own: .NET can only start once per
 * process, and if Android ends it for its memory use, the app stays.
 */
class GeneratorService : Service() {

    override fun onBind(intent: Intent): IBinder {
        val folder = File(checkNotNull(intent.getStringExtra(FOLDER)))
        Thread({
            // .NET's cryptography only works if Java loads its library.
            System.loadLibrary("System.Security.Cryptography.Native.Android")
            System.loadLibrary("generator")
            generate(File(folder, "managed").path, applicationInfo.nativeLibraryDir, folder.path)
        }, "generator").start()
        return Binder()
    }

    override fun onUnbind(intent: Intent): Boolean {
        Process.killProcess(Process.myPid())
        return false
    }

    private external fun generate(managedDir: String, nativeDir: String, dataDir: String)

    companion object {
        const val FOLDER = "folder"
    }
}
