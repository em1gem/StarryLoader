package starry.installer

import android.content.ComponentName
import android.content.Context
import android.content.ServiceConnection
import android.content.pm.PackageManager
import android.os.IBinder
import android.os.ParcelFileDescriptor
import android.os.RemoteException
import java.io.File
import java.util.concurrent.CompletableFuture
import java.util.concurrent.TimeUnit
import java.util.concurrent.TimeoutException
import rikka.shizuku.Shizuku

/** Installs through Shizuku, for people who already use it. Android then asks nothing. */
class ShizukuInstaller(private val context: Context, packageName: String, totalBytes: Long) : CopyInstaller {

    private val arguments = Shizuku.UserServiceArgs(ComponentName(context, ShellInstaller::class.java))
        .daemon(false)
        .processNameSuffix("shizuku")
        .version(1)
    private val service = CompletableFuture<IShellInstaller>()
    private val connection = object : ServiceConnection {
        override fun onServiceConnected(name: ComponentName, binder: IBinder) {
            service.complete(IShellInstaller.Stub.asInterface(binder))
        }

        override fun onServiceDisconnected(name: ComponentName) = Unit
    }
    private val shell: IShellInstaller
    private val session: Int
    private var finished = false

    init {
        if (!isReady()) throw JobFailure(context.getString(R.string.shizuku_missing))
        Shizuku.bindUserService(arguments, connection)
        try {
            shell = service.get(20, TimeUnit.SECONDS)
            session = shell.create(packageName, totalBytes)
        } catch (e: TimeoutException) {
            disconnect()
            throw JobFailure(context.getString(R.string.shizuku_missing), "Shizuku did not start the service")
        } catch (e: RuntimeException) {
            disconnect()
            throw failure(e)
        }
    }

    override fun add(apk: File) = run {
        ParcelFileDescriptor.open(apk, ParcelFileDescriptor.MODE_READ_ONLY).use {
            shell.write(session, apk.name, apk.length(), it)
        }
    }

    override fun install() {
        run { shell.commit(session) }
        finished = true
    }

    override fun close() {
        try {
            if (!finished) shell.abandon(session)
        } catch (_: RuntimeException) {
            // The session is already gone.
        } catch (_: RemoteException) {
            // Shizuku was stopped. Android removes abandoned sessions by itself.
        } finally {
            disconnect()
        }
    }

    private fun run(action: () -> Unit) = try {
        action()
    } catch (e: RuntimeException) {
        throw failure(e)
    } catch (e: RemoteException) {
        throw JobFailure(context.getString(R.string.shizuku_missing), "$e")
    }

    /** `pm` explains what went wrong, for example INSTALL_FAILED_UPDATE_INCOMPATIBLE. */
    private fun failure(e: RuntimeException) =
        JobFailure(context.getString(R.string.error_unknown, e.message ?: "$e"), "Shizuku: $e")

    private fun disconnect() = Shizuku.unbindUserService(arguments, connection, true)

    companion object {
        fun isRunning() = Shizuku.pingBinder() && !Shizuku.isPreV11()

        fun isReady() = isRunning() && Shizuku.checkSelfPermission() == PackageManager.PERMISSION_GRANTED
    }
}
