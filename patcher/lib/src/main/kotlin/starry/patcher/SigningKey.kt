package starry.patcher

import java.io.File
import java.math.BigInteger
import java.security.KeyPairGenerator
import java.security.KeyStore
import java.security.PrivateKey
import java.security.SecureRandom
import java.security.cert.X509Certificate
import java.time.Duration
import java.time.Instant
import java.util.Date
import org.bouncycastle.asn1.x500.X500Name
import org.bouncycastle.cert.jcajce.JcaX509CertificateConverter
import org.bouncycastle.cert.jcajce.JcaX509v3CertificateBuilder
import org.bouncycastle.operator.jcajce.JcaContentSignerBuilder

class SigningKey(val privateKey: PrivateKey, val certificate: X509Certificate) {

    fun save(file: File, password: CharArray) {
        val store = KeyStore.getInstance("PKCS12")
        store.load(null, password)
        store.setKeyEntry(ALIAS, privateKey, password, arrayOf(certificate))
        file.absoluteFile.parentFile.mkdirs()
        file.outputStream().use { store.store(it, password) }
    }

    companion object {
        private const val ALIAS = "starry"
        private const val KEY_BITS = 3072
        private val VALIDITY = Duration.ofDays(365L * 50)

        fun generate(): SigningKey {
            val pair = KeyPairGenerator.getInstance("RSA").apply { initialize(KEY_BITS) }.generateKeyPair()
            val name = X500Name("CN=StarryLoader local key")
            // Backdated by a day so a phone whose clock is slightly behind still accepts it.
            val start = Instant.now().minus(Duration.ofDays(1))
            val builder = JcaX509v3CertificateBuilder(
                name,
                BigInteger(64, SecureRandom()).setBit(0),
                Date.from(start),
                Date.from(start.plus(VALIDITY)),
                name,
                pair.public,
            )
            val signer = JcaContentSignerBuilder("SHA256withRSA").build(pair.private)
            return SigningKey(pair.private, JcaX509CertificateConverter().getCertificate(builder.build(signer)))
        }

        fun load(file: File, password: CharArray): SigningKey {
            val store = KeyStore.getInstance("PKCS12")
            file.inputStream().use { store.load(it, password) }
            val key = store.getKey(ALIAS, password) as? PrivateKey
                ?: throw PatchException("${file.name} does not contain a StarryLoader signing key.")
            return SigningKey(key, store.getCertificate(ALIAS) as X509Certificate)
        }
    }
}
