package starry.patcher

import com.reandroid.arsc.chunk.xml.AndroidManifestBlock
import com.reandroid.arsc.chunk.xml.ResXmlAttribute
import com.reandroid.arsc.chunk.xml.ResXmlElement

/** Moves a binary manifest from one package name to another. */
class ManifestRenamer(private val oldPackage: String, private val newPackage: String) {

    fun rename(manifest: AndroidManifestBlock) {
        // Attribute names can be stripped from a binary manifest, so attributes are matched by resource id.
        manifest.elements().forEach { element ->
            if (element.name in CLASS_ELEMENTS) {
                CLASS_ATTRIBUTES.forEach { id -> element.edit(id, ::fullClassName) }
            }
            if (element.name in PERMISSION_ELEMENTS) {
                element.edit(Attr.NAME, ::ownName)
            }
            OWN_NAME_ATTRIBUTES.forEach { id -> element.edit(id, ::ownName) }
            element.edit(Attr.AUTHORITIES) { it.split(';').joinToString(";", transform = ::ownName) }
        }
        // Apps that share a user id must have the same signer, which a re-signed copy never does.
        manifest.manifestElement.removeAttributesWithId(Attr.SHARED_USER_ID)
        manifest.packageName = newPackage
    }

    private fun ownName(value: String): String = when {
        value == oldPackage -> newPackage
        value.startsWith("$oldPackage.") -> newPackage + value.removePrefix(oldPackage)
        else -> value
    }

    private fun fullClassName(value: String): String = when {
        value.startsWith(".") -> oldPackage + value
        '.' !in value -> "$oldPackage.$value"
        else -> value
    }

    private fun ResXmlElement.edit(attributeId: Int, change: (String) -> String) {
        val attribute: ResXmlAttribute = searchAttributeByResourceId(attributeId) ?: return
        val value = attribute.valueAsString ?: return
        val changed = change(value)
        if (changed != value) attribute.valueAsString = changed
    }

    private object Attr {
        const val NAME = 0x01010003
        const val MANAGE_SPACE_ACTIVITY = 0x01010004
        const val PERMISSION = 0x01010006
        const val READ_PERMISSION = 0x01010007
        const val WRITE_PERMISSION = 0x01010008
        const val SHARED_USER_ID = 0x0101000b
        const val PROCESS = 0x01010011
        const val TASK_AFFINITY = 0x01010012
        const val AUTHORITIES = 0x01010018
        const val TARGET_PACKAGE = 0x01010021
        const val TARGET_ACTIVITY = 0x01010202
        const val BACKUP_AGENT = 0x0101027f
        const val PARENT_ACTIVITY_NAME = 0x010103a7
        const val APP_COMPONENT_FACTORY = 0x0101057a
    }

    private companion object {
        val CLASS_ELEMENTS = setOf(
            "application", "activity", "activity-alias", "service", "receiver", "provider", "instrumentation",
        )
        val CLASS_ATTRIBUTES = listOf(
            Attr.NAME, Attr.TARGET_ACTIVITY, Attr.PARENT_ACTIVITY_NAME, Attr.BACKUP_AGENT,
            Attr.MANAGE_SPACE_ACTIVITY, Attr.APP_COMPONENT_FACTORY,
        )
        val PERMISSION_ELEMENTS = setOf(
            "permission", "permission-group", "permission-tree", "uses-permission", "uses-permission-sdk-23",
        )
        val OWN_NAME_ATTRIBUTES = listOf(
            Attr.PERMISSION, Attr.READ_PERMISSION, Attr.WRITE_PERMISSION, Attr.PROCESS, Attr.TASK_AFFINITY,
            Attr.TARGET_PACKAGE,
        )
    }
}

internal fun AndroidManifestBlock.elements(): List<ResXmlElement> =
    recursive(ResXmlElement::class.java).asSequence().toList()
