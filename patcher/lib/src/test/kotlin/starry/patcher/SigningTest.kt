package starry.patcher

import com.reandroid.apk.ApkModule
import com.reandroid.archive.ByteInputSource
import com.reandroid.archive.ZipEntryMap
import com.reandroid.arsc.chunk.xml.AndroidManifestBlock
import java.io.File
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertThrows
import org.junit.jupiter.api.Test
import org.junit.jupiter.api.io.TempDir

class SigningTest {

    @TempDir
    lateinit var dir: File

    @Test
    fun `a saved key signs with the same certificate after loading`() {
        val key = SigningKey.generate()
        val file = File(dir, "keys/key.p12")
        key.save(file, PASSWORD)

        assertEquals(sign("a.apk", key), sign("b.apk", SigningKey.load(file, PASSWORD)))
    }

    @Test
    fun `an unsigned APK is rejected`() {
        assertThrows(PatchException::class.java) { ApkSignatures.signerSha256(unsignedApk("c.apk")) }
    }

    @Test
    fun `an APK from another signer is not patched`() {
        val key = SigningKey.generate()
        val apk = File(dir, "d.apk")
        ApkSignatures.sign(unsignedApk("raw.apk"), apk, key)

        assertThrows(PatchException::class.java) {
            GamePatcher(Identity("com.example.copy", "Copy"), key).patch(listOf(apk), File(dir, "out"))
        }
    }

    private fun sign(name: String, key: SigningKey): String {
        val output = File(dir, "signed-$name")
        ApkSignatures.sign(unsignedApk(name), output, key)
        return ApkSignatures.signerSha256(output)
    }

    private fun unsignedApk(name: String): File {
        val manifest = AndroidManifestBlock.empty().apply {
            packageName = "com.example.game"
            versionCode = 1
            minSdkVersion = 32
            targetSdkVersion = 36
        }
        val apk = File(dir, name)
        ApkModule(ZipEntryMap()).use { module ->
            module.setManifest(manifest)
            module.zipEntryMap.add(ByteInputSource(byteArrayOf(1, 2, 3), "assets/data.bin"))
            module.writeApk(apk)
        }
        return apk
    }

    private companion object {
        val PASSWORD = "test".toCharArray()
    }
}
