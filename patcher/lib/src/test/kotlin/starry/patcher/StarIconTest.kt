package starry.patcher

import com.reandroid.apk.ApkModule
import com.reandroid.archive.ByteInputSource
import com.reandroid.arsc.chunk.TableBlock
import com.reandroid.arsc.chunk.xml.AndroidManifestBlock
import com.reandroid.arsc.chunk.xml.ResXmlDocument
import com.reandroid.arsc.value.ValueType
import org.junit.jupiter.api.Assertions.assertArrayEquals
import org.junit.jupiter.api.Test
import org.junit.jupiter.params.ParameterizedTest
import org.junit.jupiter.params.provider.EnumSource

class StarIconTest {

    private val table = TableBlock()
    private val resources = table.newPackage(0x7f, "com.example.game")
    private val module = ApkModule().apply {
        tableBlock = table
        setManifest(AndroidManifestBlock.empty().apply { packageName = "com.example.game" })
    }

    @ParameterizedTest
    @EnumSource(GameEdition::class)
    fun `replaces the foreground at every density and keeps the background`(edition: GameEdition) {
        val background = image("background", "hdpi")
        val foreground = image("foreground", "hdpi")
        image("foreground", "xxhdpi")
        module.androidManifest.iconResourceId = adaptiveIcon(background, foreground)

        StarIcon.apply(module, edition)

        assertArrayEquals(StarIcon.image(edition), content("res/foreground-hdpi.png"))
        assertArrayEquals(StarIcon.image(edition), content("res/foreground-xxhdpi.png"))
        assertArrayEquals(ORIGINAL, content("res/background-hdpi.png"))
    }

    @Test
    fun `leaves an icon without layers alone`() {
        module.androidManifest.iconResourceId = image("plain", "hdpi")

        StarIcon.apply(module, GameEdition.FREE)

        assertArrayEquals(ORIGINAL, content("res/plain-hdpi.png"))
    }

    private fun image(name: String, density: String): Int = file(name, density, "res/$name-$density.png", ORIGINAL)

    private fun adaptiveIcon(background: Int, foreground: Int): Int {
        val document = ResXmlDocument()
        val root = document.newElement("adaptive-icon")
        for ((layer, id) in listOf("background" to background, "foreground" to foreground)) {
            root.newElement(layer).getOrCreateAndroidAttribute("drawable", DRAWABLE)
                .setTypeAndData(ValueType.REFERENCE, id)
        }
        document.refreshFull()
        return file("icon", "anydpi-v26", "res/icon.xml", document.bytes)
    }

    private fun file(name: String, qualifiers: String, path: String, bytes: ByteArray): Int {
        val entry = resources.getOrCreate("-$qualifiers", "mipmap", name)
        entry.setValueAsString(path)
        module.zipEntryMap.add(ByteInputSource(bytes, path))
        return entry.resourceId
    }

    private fun content(path: String): ByteArray = module.zipEntryMap.getInputSource(path).openStream().use { it.readBytes() }

    private companion object {
        const val DRAWABLE = 0x01010199
        val ORIGINAL = byteArrayOf(1, 2, 3)
    }
}
