package starry.patcher

import com.android.apksig.ApkSigner
import com.android.apksig.ApkVerifier
import com.android.apksig.KeyConfig
import java.io.File
import java.security.MessageDigest
import java.security.cert.X509Certificate

object ApkSignatures {

    /** Returns the SHA-256 of the only signing certificate, or throws if the APK is not validly signed. */
    fun signerSha256(apk: File): String {
        val result = ApkVerifier.Builder(apk).build().verify()
        if (!result.isVerified) {
            throw PatchException("${apk.name} is damaged or not signed correctly: ${result.errors.joinToString()}")
        }
        val certificate = result.signerCertificates.singleOrNull()
            ?: throw PatchException("${apk.name} has ${result.signerCertificates.size} signers, expected one.")
        return certificate.sha256()
    }

    fun sign(input: File, output: File, key: SigningKey) {
        val signer = ApkSigner.SignerConfig.Builder("starry", KeyConfig.Jca(key.privateKey), listOf(key.certificate))
            .build()
        ApkSigner.Builder(listOf(signer))
            .setInputApk(input)
            .setOutputApk(output)
            .setV1SigningEnabled(false)
            .setV2SigningEnabled(true)
            .setV3SigningEnabled(true)
            .build()
            .sign()
    }
}

fun X509Certificate.sha256(): String = sha256Hex(encoded)

fun sha256Hex(bytes: ByteArray): String =
    MessageDigest.getInstance("SHA-256").digest(bytes).joinToString("") { "%02x".format(it) }
