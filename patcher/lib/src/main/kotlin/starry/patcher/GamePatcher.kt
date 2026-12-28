package starry.patcher

import com.reandroid.apk.ApkModule
import com.reandroid.arsc.chunk.xml.AndroidManifestBlock
import java.io.File

class GamePatcher(
    private val edition: GameEdition,
    private val kind: CopyKind,
    private val key: SigningKey,
    private val installer: InstallerApp?,
) {

    /** Throws if [apk] is not an untouched part of a supported game version. */
    fun check(apk: File) {
        if (ApkSignatures.signerSha256(apk) != edition.signerSha256) {
            throw PatchException("${apk.name} is not signed by the game's developer, so it will not be patched.")
        }
        val manifest = readManifest(apk)
        if (manifest.packageName != edition.packageName) {
            throw PatchException("${apk.name} belongs to ${manifest.packageName}, not to ${edition.displayName}.")
        }
        if (manifest.versionCode !in edition.versionCodes) {
            throw PatchException("${edition.displayName} build ${manifest.versionCode} is not supported yet.")
        }
    }

    /** Writes a renamed copy of [apk], signed with this patcher's key, to [output]. */
    fun patch(apk: File, output: File) {
        output.absoluteFile.parentFile.mkdirs()
        val unsigned = File(output.path + ".unsigned")
        try {
            rewrite(apk, unsigned)
            ApkSignatures.sign(unsigned, output, key)
        } finally {
            unsigned.delete()
        }
    }

    private fun rewrite(input: File, output: File) {
        val newPackage = kind.packageName(edition)
        ApkModule.loadApkFile(input).use { module ->
            val manifest = module.androidManifest
            ManifestRenamer(edition.packageName, newPackage).rename(manifest)
            if (!manifest.isSplit) {
                setLabel(manifest)
                StarIcon.apply(module, edition)
                Bootstrap.addCode(module, installer)
            }
            Bootstrap.addLibraries(module)
            if (module.hasTableBlock()) {
                // Libraries look resources up by the running package name, so the table has to match it.
                module.tableBlock.getPackages(edition.packageName).asSequence().toList()
                    .forEach { it.name = newPackage }
            }
            module.zipEntryMap.toArray()
                .filter { it.name == SOURCE_STAMP || SIGNATURE_FILE.matches(it.name) }
                .forEach { module.zipEntryMap.remove(it) }
            module.writeApk(output)
        }
    }

    private fun setLabel(manifest: AndroidManifestBlock) {
        manifest.setApplicationLabel(kind.label(edition))
        // The launcher shows the activity's own label when it has one.
        manifest.mainActivity.removeAttributesWithId(LABEL_ATTRIBUTE)
    }

    companion object {
        private const val LABEL_ATTRIBUTE = 0x01010001
        private const val SOURCE_STAMP = "stamp-cert-sha256"
        private val SIGNATURE_FILE = Regex("META-INF/(MANIFEST\\.MF|[^/]+\\.(SF|RSA|DSA|EC))")

        fun editionOf(baseApk: File): GameEdition {
            val packageName = readManifest(baseApk).packageName
            return GameEdition.ofPackage(packageName)
                ?: throw PatchException("$packageName is not a supported game.")
        }

        private fun readManifest(apk: File): AndroidManifestBlock =
            ApkModule.loadApkFile(apk).use { it.androidManifest }
    }
}
