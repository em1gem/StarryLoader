package starry.patcher

import com.reandroid.apk.ApkModule
import com.reandroid.archive.ByteInputSource
import com.reandroid.arsc.chunk.xml.AndroidManifestBlock

/** Adds the code that starts StarryLoader inside a copy. */
internal object Bootstrap {

    const val PROVIDER = "starry.bootstrap.BootstrapProvider"

    private const val NAME = 0x01010003
    private const val EXPORTED = 0x01010010
    private const val AUTHORITIES = 0x01010018
    private const val INIT_ORDER = 0x0101001a

    const val MANAGED_ASSET = "assets/starryloader/managed.zip"
    val DEX_FILES = listOf("classes.dex", "libSystem.Security.Cryptography.Native.Android.dex")
    val LIBRARIES = listOf(
        "libstarry.so",
        "libcoreclr.so",
        "libclrjit.so",
        "libSystem.Native.so",
        "libSystem.Globalization.Native.so",
        "libSystem.IO.Compression.Native.so",
        "libSystem.Security.Cryptography.Native.Android.so",
    )

    private const val LIBRARY_FOLDER = "lib/arm64-v8a"
    private val DEX_FILE = Regex("classes(\\d*)\\.dex")

    /** Expects the manifest to have the copy's package name already. */
    fun addCode(module: ApkModule) {
        val lastDex = module.zipEntryMap.toArray()
            .mapNotNull { DEX_FILE.matchEntire(it.name) }
            .maxOf { it.groupValues[1].toIntOrNull() ?: 1 }
        DEX_FILES.forEachIndexed { index, name ->
            module.zipEntryMap.add(ByteInputSource(fileForCopies(name), "classes${lastDex + 1 + index}.dex"))
        }
        module.zipEntryMap.add(ByteInputSource(fileForCopies("managed.zip"), MANAGED_ASSET))
        addProvider(module.androidManifest)
    }

    /** The native libraries go next to the game's own, in whichever APK holds them. */
    fun addLibraries(module: ApkModule) {
        val gameLibrary = module.zipEntryMap.getInputSource("$LIBRARY_FOLDER/libil2cpp.so") ?: return
        for (name in LIBRARIES) {
            val library = ByteInputSource(fileForCopies(name), "$LIBRARY_FOLDER/$name")
            library.method = gameLibrary.method
            module.zipEntryMap.add(library)
        }
    }

    private fun addProvider(manifest: AndroidManifestBlock) {
        val provider = manifest.applicationElement.newElement("provider")
        provider.getOrCreateAndroidAttribute("name", NAME).valueAsString = PROVIDER
        provider.getOrCreateAndroidAttribute("authorities", AUTHORITIES).valueAsString =
            "${manifest.packageName}.starryloader"
        provider.getOrCreateAndroidAttribute("exported", EXPORTED).valueAsBoolean = false
        // Higher numbers start first. The game's other providers use 100 at most.
        provider.getOrCreateAndroidAttribute("initOrder", INIT_ORDER).setValueAsDecimal(Int.MAX_VALUE)
        manifest.refreshFull()
    }
}
