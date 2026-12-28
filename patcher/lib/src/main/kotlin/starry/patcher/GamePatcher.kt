package starry.patcher

import com.reandroid.apk.ApkModule
import com.reandroid.arsc.chunk.xml.AndroidManifestBlock
import java.io.File

data class Identity(val packageName: String, val label: String)

class GamePatcher(
    private val identity: Identity,
    private val key: SigningKey,
    private val onStep: (String) -> Unit = {},
) {

    /** Writes a renamed, re-signed copy of every APK to [outputDir], keeping the file names. */
    fun patch(apks: List<File>, outputDir: File): List<File> {
        apks.forEach { apk ->
            onStep("Checking ${apk.name}")
            checkOriginal(apk)
        }
        outputDir.mkdirs()
        return apks.map { apk ->
            onStep("Patching ${apk.name}")
            val unsigned = File(outputDir, "${apk.name}.unsigned")
            val signed = File(outputDir, apk.name)
            try {
                rewrite(apk, unsigned)
                ApkSignatures.sign(unsigned, signed, key)
            } finally {
                unsigned.delete()
            }
            signed
        }
    }

    private fun checkOriginal(apk: File) {
        if (ApkSignatures.signerSha256(apk) != SupportedGame.SIGNER_SHA256) {
            throw PatchException("${apk.name} is not signed by the game's developer, so it will not be patched.")
        }
        ApkModule.loadApkFile(apk).use { module ->
            val manifest = module.androidManifest
            if (manifest.packageName != SupportedGame.PACKAGE_NAME) {
                throw PatchException("${apk.name} belongs to ${manifest.packageName}, not to Fractal Space.")
            }
            if (manifest.versionCode !in SupportedGame.VERSION_CODES) {
                throw PatchException("Game build ${manifest.versionCode} is not supported yet.")
            }
        }
    }

    private fun rewrite(input: File, output: File) {
        ApkModule.loadApkFile(input).use { module ->
            val manifest = module.androidManifest
            ManifestRenamer(SupportedGame.PACKAGE_NAME, identity.packageName).rename(manifest)
            if (!manifest.isSplit) setLabel(manifest)
            if (module.hasTableBlock()) {
                // Libraries look resources up by the running package name, so the table has to match it.
                module.tableBlock.getPackages(SupportedGame.PACKAGE_NAME).asSequence().toList()
                    .forEach { it.name = identity.packageName }
            }
            module.zipEntryMap.toArray()
                .filter { it.name == SOURCE_STAMP || SIGNATURE_FILE.matches(it.name) }
                .forEach { module.zipEntryMap.remove(it) }
            module.writeApk(output)
        }
    }

    private fun setLabel(manifest: AndroidManifestBlock) {
        manifest.setApplicationLabel(identity.label)
        // The launcher shows the activity's own label when it has one.
        manifest.mainActivity.removeAttributesWithId(LABEL_ATTRIBUTE)
    }

    private companion object {
        const val LABEL_ATTRIBUTE = 0x01010001
        const val SOURCE_STAMP = "stamp-cert-sha256"
        val SIGNATURE_FILE = Regex("META-INF/(MANIFEST\\.MF|[^/]+\\.(SF|RSA|DSA|EC))")
    }
}
