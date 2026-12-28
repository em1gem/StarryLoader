package starry.patcher

import com.reandroid.apk.ApkModule
import com.reandroid.archive.ByteInputSource

/** Swaps the logo on the game's launcher icon for a star. The background stays the game's own. */
internal object StarIcon {

    private const val DRAWABLE_ATTRIBUTE = 0x01010199

    fun apply(module: ApkModule, edition: GameEdition) {
        val star = image(edition)
        val manifest = module.androidManifest
        listOf(manifest.iconResourceId, manifest.roundIconResourceId)
            .flatMap { filesOf(module, it) }
            .filter { it.endsWith(".xml") }
            .mapNotNull { foregroundId(module, it) }
            .distinct()
            .flatMap { filesOf(module, it) }
            // The launcher scales icon layers to fit, so one image serves every screen density.
            .forEach { module.zipEntryMap.add(ByteInputSource(star, it)) }
    }

    fun image(edition: GameEdition): ByteArray {
        val name = when (edition) {
            GameEdition.FREE -> "star.png"
            GameEdition.HD -> "star-hd.png"
        }
        return checkNotNull(StarIcon::class.java.getResourceAsStream(name)) { "$name is missing from the patcher" }
            .use { it.readBytes() }
    }

    private fun foregroundId(module: ApkModule, iconPath: String): Int? =
        module.loadResXmlDocument(iconPath).documentElement
            .getElement("foreground")
            ?.searchAttributeByResourceId(DRAWABLE_ATTRIBUTE)
            ?.data

    private fun filesOf(module: ApkModule, resourceId: Int): List<String> {
        val resource = module.tableBlock.getResource(resourceId) ?: return emptyList()
        return resource.iterator().asSequence().mapNotNull { it.resValue?.valueAsString }.toList()
    }
}
