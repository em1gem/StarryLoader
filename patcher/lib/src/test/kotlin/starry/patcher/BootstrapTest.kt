package starry.patcher

import com.reandroid.apk.ApkModule
import com.reandroid.archive.ByteInputSource
import com.reandroid.arsc.chunk.xml.AndroidManifestBlock
import java.util.zip.ZipEntry
import org.junit.jupiter.api.Assertions.assertArrayEquals
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertFalse
import org.junit.jupiter.api.Assertions.assertNull
import org.junit.jupiter.api.Test

class BootstrapTest {

    private val module = ApkModule().apply {
        setManifest(AndroidManifestBlock.empty().apply {
            packageName = "com.example.game.starry"
            getOrCreateApplicationElement()
        })
    }

    @Test
    fun `adds its code after the game's last DEX file`() {
        add("classes.dex")
        add("classes2.dex")

        Bootstrap.addCode(module)

        assertArrayEquals(bundledFile("classes.dex.bin"), content("classes3.dex"))
        assertArrayEquals(ORIGINAL, content("classes2.dex"))
    }

    @Test
    fun `registers a private provider that starts first`() {
        add("classes.dex")

        Bootstrap.addCode(module)

        val provider = module.androidManifest.applicationElement.getElements("provider").next()
        fun value(id: Int) = provider.searchAttributeByResourceId(id)
        assertEquals(Bootstrap.PROVIDER, value(0x01010003).valueAsString)
        assertEquals("com.example.game.starry.starryloader", value(0x01010018).valueAsString)
        assertFalse(value(0x01010010).valueAsBoolean)
        assertEquals(Int.MAX_VALUE, value(0x0101001a).data)
    }

    @Test
    fun `stores its library the way the game stores its own`() {
        add("lib/arm64-v8a/libil2cpp.so").method = ZipEntry.STORED

        Bootstrap.addLibrary(module)

        assertEquals(ZipEntry.STORED, module.zipEntryMap.getInputSource(LIBRARY).method)
        assertArrayEquals(bundledFile("libstarry.so.bin"), content(LIBRARY))
    }

    @Test
    fun `adds no library to parts without the game engine`() {
        Bootstrap.addLibrary(module)

        assertNull(module.zipEntryMap.getInputSource(LIBRARY))
    }

    private fun add(path: String) = ByteInputSource(ORIGINAL, path).also { module.zipEntryMap.add(it) }

    private fun content(path: String): ByteArray =
        module.zipEntryMap.getInputSource(path).openStream().use { it.readBytes() }

    private companion object {
        const val LIBRARY = "lib/arm64-v8a/libstarry.so"
        val ORIGINAL = byteArrayOf(1, 2, 3)
    }
}
