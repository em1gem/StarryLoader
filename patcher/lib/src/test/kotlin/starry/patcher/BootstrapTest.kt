package starry.patcher

import com.reandroid.apk.ApkModule
import com.reandroid.archive.ByteInputSource
import com.reandroid.arsc.chunk.xml.AndroidManifestBlock
import java.util.zip.ZipEntry
import java.util.zip.ZipInputStream
import org.junit.jupiter.api.Assertions.assertArrayEquals
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertFalse
import org.junit.jupiter.api.Assertions.assertTrue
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

        Bootstrap.addCode(module, null)

        Bootstrap.DEX_FILES.forEachIndexed { index, name ->
            assertArrayEquals(fileForCopies(name), content("classes${3 + index}.dex"))
        }
        assertArrayEquals(ORIGINAL, content("classes2.dex"))
    }

    @Test
    fun `registers a private provider that starts first`() {
        add("classes.dex")

        Bootstrap.addCode(module, null)

        val provider = module.androidManifest.applicationElement.getElements("provider").next()
        fun value(id: Int) = provider.searchAttributeByResourceId(id)
        assertEquals(Bootstrap.PROVIDER, value(0x01010003).valueAsString)
        assertEquals("com.example.game.starry.starryloader", value(0x01010018).valueAsString)
        assertFalse(value(0x01010010).valueAsBoolean)
        assertEquals(Int.MAX_VALUE, value(0x0101001a).data)
    }

    @Test
    fun `lets only the app that made the copy reach it`() {
        add("classes.dex")

        Bootstrap.addCode(module, InstallerApp("com.example.installer", "ab12"))

        val provider = module.androidManifest.applicationElement.getElements("provider").asSequence().last()
        fun value(id: Int) = provider.searchAttributeByResourceId(id)
        assertEquals(Bootstrap.CHANNEL, value(0x01010003).valueAsString)
        assertEquals("com.example.game.starry.starryloader.app", value(0x01010018).valueAsString)
        assertEquals(":starryloader", value(0x01010011).valueAsString)
        assertTrue(value(0x01010010).valueAsBoolean)
        assertEquals(
            listOf("com.example.installer", "ab12", Bootstrap.nativeVersion, Bootstrap.managedVersion),
            String(content(Bootstrap.APP_ASSET)).lines(),
        )
    }

    @Test
    fun `has no way in when no app made the copy`() {
        add("classes.dex")

        Bootstrap.addCode(module, null)

        assertEquals(1, module.androidManifest.applicationElement.getElements("provider").asSequence().count())
        assertFalse(module.zipEntryMap.contains(Bootstrap.APP_ASSET))
    }

    @Test
    fun `adds the assemblies with the managed host among them`() {
        add("classes.dex")

        Bootstrap.addCode(module, null)

        val names = ZipInputStream(content(Bootstrap.MANAGED_ASSET).inputStream()).use { zip ->
            generateSequence { zip.nextEntry }.map { it.name }.toSet()
        }
        assertTrue(names.containsAll(listOf("StarryLoader.Host.dll", "System.Private.CoreLib.dll")), "$names")
    }

    @Test
    fun `stores its libraries the way the game stores its own`() {
        add("lib/arm64-v8a/libil2cpp.so").method = ZipEntry.STORED

        Bootstrap.addLibraries(module)

        for (name in Bootstrap.LIBRARIES) {
            assertEquals(ZipEntry.STORED, module.zipEntryMap.getInputSource("lib/arm64-v8a/$name").method)
            assertArrayEquals(fileForCopies(name), content("lib/arm64-v8a/$name"))
        }
    }

    @Test
    fun `adds no library to parts without the game engine`() {
        val before = module.zipEntryMap.size()

        Bootstrap.addLibraries(module)

        assertEquals(before, module.zipEntryMap.size())
    }

    private fun add(path: String) = ByteInputSource(ORIGINAL, path).also { module.zipEntryMap.add(it) }

    private fun content(path: String): ByteArray =
        module.zipEntryMap.getInputSource(path).openStream().use { it.readBytes() }

    private companion object {
        val ORIGINAL = byteArrayOf(1, 2, 3)
    }
}
