package starry.patcher

import java.util.zip.ZipInputStream
import kotlin.random.Random
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertThrows
import org.junit.jupiter.api.Assertions.assertTrue
import org.junit.jupiter.api.Test

class ModFileTest {

    // examples/HelloStarry, built.
    private val mod = javaClass.getResourceAsStream("HelloStarry.dll")!!.use { it.readBytes() }

    @Test
    fun `reads what a mod says about itself`() {
        val info = ModFile.read(mod)

        assertEquals(listOf("HelloStarry", "Hello Starry", "1.0.0", "StarryLoader"), listOf(info.id, info.name, info.version, info.author))
        assertTrue(info.offByDefault)
    }

    @Test
    fun `refuses an assembly that is no mod`() {
        val libraries = ZipInputStream(Bootstrap.managedFiles().inputStream()).use { zip ->
            generateSequence { zip.nextEntry }.filter { it.name.endsWith(".dll") }.map { zip.readBytes() }.toList()
        }

        // Every assembly in the bundle, large and small, to try all the table layouts.
        libraries.forEach { assertThrows(PatchException::class.java) { ModFile.read(it) } }
    }

    @Test
    fun `refuses damaged and unrelated files`() {
        for (length in 0..mod.size / 2 step 97) {
            assertThrows(PatchException::class.java) { ModFile.read(mod.copyOf(length)) }
        }
        val random = Random(1)
        repeat(20_000) {
            val damaged = mod.copyOf()
            repeat(1 + random.nextInt(8)) { damaged[random.nextInt(damaged.size)] = random.nextInt().toByte() }
            // Some changes don't matter. The others have to be refused, not to end in another error.
            try {
                ModFile.read(damaged)
            } catch (_: PatchException) {
            }
        }
        assertThrows(PatchException::class.java) { ModFile.read("Not a DLL".repeat(100).toByteArray()) }
    }
}
