package starry.patcher

import com.reandroid.arsc.chunk.xml.AndroidManifestBlock
import com.reandroid.arsc.chunk.xml.ResXmlElement
import java.io.ByteArrayInputStream
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertFalse
import org.junit.jupiter.api.Test

class ManifestRenamerTest {

    private val manifest = AndroidManifestBlock.empty().apply { packageName = OLD }

    @Test
    fun `changes the package name`() {
        assertEquals(NEW, renamed().packageName)
    }

    @Test
    fun `renames every provider authority that belongs to the app`() {
        component("provider", "com.lib.Provider").setText("authorities", AUTHORITIES, "$OLD.a;com.other.b;$OLD.c")

        assertEquals("$NEW.a;com.other.b;$NEW.c", renamed().single("provider").text(AUTHORITIES))
    }

    @Test
    fun `renames own permissions where they are declared, requested and required`() {
        manifest.manifestElement.newElement("permission").setText("name", NAME, "$OLD.SECRET")
        manifest.manifestElement.newElement("uses-permission").setText("name", NAME, "$OLD.SECRET")
        component("receiver", "com.lib.Receiver").setText("permission", PERMISSION, "$OLD.SECRET")

        val result = renamed()

        assertEquals("$NEW.SECRET", result.single("permission").text(NAME))
        assertEquals("$NEW.SECRET", result.single("uses-permission").text(NAME))
        assertEquals("$NEW.SECRET", result.single("receiver").text(PERMISSION))
    }

    @Test
    fun `leaves other apps' permissions and similarly named packages alone`() {
        manifest.manifestElement.newElement("uses-permission").setText("name", NAME, "android.permission.CAMERA")
        component("provider", "com.lib.Provider").setText("authorities", AUTHORITIES, "${OLD}tv.files")

        val result = renamed()

        assertEquals("android.permission.CAMERA", result.single("uses-permission").text(NAME))
        assertEquals("${OLD}tv.files", result.single("provider").text(AUTHORITIES))
    }

    @Test
    fun `expands relative class names to the original package`() {
        component("activity", ".MainActivity")
        component("service", "SyncService")

        val result = renamed()

        assertEquals("$OLD.MainActivity", result.single("activity").text(NAME))
        assertEquals("$OLD.SyncService", result.single("service").text(NAME))
    }

    @Test
    fun `keeps full class names that start with the old package`() {
        component("activity", "$OLD.MainActivity")

        assertEquals("$OLD.MainActivity", renamed().single("activity").text(NAME))
    }

    @Test
    fun `renames own process and task names but keeps private process names`() {
        component("activity", "com.lib.A").setText("taskAffinity", TASK_AFFINITY, "$OLD.task")
        component("service", "com.lib.S").setText("process", PROCESS, ":remote")

        val result = renamed()

        assertEquals("$NEW.task", result.single("activity").text(TASK_AFFINITY))
        assertEquals(":remote", result.single("service").text(PROCESS))
    }

    @Test
    fun `drops the shared user id`() {
        manifest.manifestElement.setText("sharedUserId", SHARED_USER_ID, "$OLD.shared")

        assertFalse(renamed().manifestElement.hasAttribute(SHARED_USER_ID))
    }

    /** Reads the result back from bytes, so the tests see what Android would. */
    private fun renamed(): AndroidManifestBlock {
        ManifestRenamer(OLD, NEW).rename(manifest)
        manifest.refreshFull()
        return AndroidManifestBlock.load(ByteArrayInputStream(manifest.bytes))
    }

    private fun component(tag: String, className: String): ResXmlElement =
        manifest.orCreateApplicationElement.newElement(tag).also { it.setText("name", NAME, className) }

    private fun ResXmlElement.setText(name: String, id: Int, value: String) {
        getOrCreateAndroidAttribute(name, id).valueAsString = value
    }

    private fun ResXmlElement.text(id: Int): String = searchAttributeByResourceId(id).valueAsString

    private fun AndroidManifestBlock.single(tag: String) = elements().single { it.name == tag }

    private companion object {
        const val OLD = "com.example.game"
        const val NEW = "com.example.game.copy"
        const val NAME = 0x01010003
        const val PERMISSION = 0x01010006
        const val SHARED_USER_ID = 0x0101000b
        const val PROCESS = 0x01010011
        const val TASK_AFFINITY = 0x01010012
        const val AUTHORITIES = 0x01010018
    }
}
