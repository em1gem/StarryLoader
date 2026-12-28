package starry.patcher

import com.reandroid.apk.ApkModule
import com.reandroid.archive.ByteInputSource
import com.reandroid.arsc.value.ValueType

/** Replaces the background of adaptive launcher icons with a plain colour, so copies stand out. */
internal object IconMarker {

    private const val DRAWABLE_ATTRIBUTE = 0x01010199
    private const val BACKGROUND_COLOR = 0xFF6A1B3D.toInt()

    fun mark(module: ApkModule) {
        val manifest = module.androidManifest
        listOf(manifest.iconResourceId, manifest.roundIconResourceId)
            .filter { it != 0 }
            .flatMap { iconFiles(module, it) }
            .distinct()
            .forEach { recolor(module, it) }
    }

    private fun iconFiles(module: ApkModule, resourceId: Int): List<String> {
        val resource = module.tableBlock.getResource(resourceId) ?: return emptyList()
        return resource.iterator().asSequence()
            .mapNotNull { it.resValue?.valueAsString }
            .filter { it.endsWith(".xml") }
            .toList()
    }

    private fun recolor(module: ApkModule, path: String) {
        val document = module.loadResXmlDocument(path)
        val background = document.documentElement.getElement("background") ?: return
        val drawable = background.searchAttributeByResourceId(DRAWABLE_ATTRIBUTE) ?: return
        drawable.setTypeAndData(ValueType.COLOR_ARGB8, BACKGROUND_COLOR)
        document.refreshFull()
        module.zipEntryMap.add(ByteInputSource(document.bytes, path))
    }
}
