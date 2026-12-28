package starry.installer

import android.content.Context
import android.content.pm.PackageInfo
import android.content.pm.PackageManager
import java.io.File
import starry.patcher.CopyKind
import starry.patcher.GameEdition
import starry.patcher.sha256Hex

class InstalledGame(
    val edition: GameEdition,
    val versionName: String,
    val versionCode: Long,
    val apks: List<File>,
    val copy: InstalledCopy?,
) {
    val copyPackage = CopyKind.PLAYER.packageName(edition)

    val isSupported get() = versionCode.toInt() in edition.versionCodes

    companion object {
        fun findAll(context: Context): List<InstalledGame> = GameEdition.entries.mapNotNull { find(context, it) }

        fun find(context: Context, edition: GameEdition): InstalledGame? {
            val info = context.packageManager.findPackage(edition.packageName) ?: return null
            val app = info.applicationInfo
            val paths = listOf(app.sourceDir) + app.splitSourceDirs.orEmpty()
            val copy = context.packageManager.findPackage(CopyKind.PLAYER.packageName(edition))
            return InstalledGame(edition, info.versionName, info.longVersionCode, paths.map(::File), copy?.let(::InstalledCopy))
        }

        private fun PackageManager.findPackage(name: String): PackageInfo? = try {
            getPackageInfo(name, PackageManager.GET_SIGNING_CERTIFICATES)
        } catch (_: PackageManager.NameNotFoundException) {
            null
        }
    }
}

class InstalledCopy(info: PackageInfo) {
    val versionCode: Long = info.longVersionCode
    val signerSha256: String = sha256Hex(info.signingInfo.apkContentsSigners.single().toByteArray())
}
