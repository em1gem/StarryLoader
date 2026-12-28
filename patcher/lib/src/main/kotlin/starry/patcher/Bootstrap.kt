package starry.patcher

import com.reandroid.apk.ApkModule
import com.reandroid.archive.ByteInputSource
import com.reandroid.arsc.chunk.xml.AndroidManifestBlock
import com.reandroid.arsc.chunk.xml.ResXmlElement

/** Adds the code that starts StarryLoader inside a copy. */
object Bootstrap {

    internal const val PROVIDER = "starry.bootstrap.BootstrapProvider"
    internal const val CHANNEL = "starry.bootstrap.AppChannel"
    internal const val APP_ASSET = "assets/starryloader/app.txt"

    private const val NAME = 0x01010003
    private const val EXPORTED = 0x01010010
    private const val PROCESS = 0x01010011
    private const val AUTHORITIES = 0x01010018
    private const val INIT_ORDER = 0x0101001a

    internal const val MANAGED_ASSET = "assets/starryloader/managed.zip"
    internal val DEX_FILES = listOf("classes.dex", "libSystem.Security.Cryptography.Native.Android.dex")
    internal val LIBRARIES = listOf(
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

    /** Identifies the files that only a new install can change. */
    val nativeVersion: String by lazy { sha256Hex((DEX_FILES + LIBRARIES).map(::fileForCopies).reduce(ByteArray::plus)) }

    /** Identifies the .NET files, which the app can also send to an installed copy. */
    val managedVersion: String by lazy { sha256Hex(managedFiles()) }

    /** A zip with the .NET class libraries and StarryLoader itself. */
    fun managedFiles(): ByteArray = fileForCopies("managed.zip")

    /** The authority through which the StarryLoader app reaches a copy. */
    fun channelAuthority(copyPackage: String) = "$copyPackage.starryloader.app"

    /** Expects the manifest to have the copy's package name already. Without an [installer], no app can reach the copy. */
    internal fun addCode(module: ApkModule, installer: InstallerApp?) {
        val lastDex = module.zipEntryMap.toArray()
            .mapNotNull { DEX_FILE.matchEntire(it.name) }
            .maxOf { it.groupValues[1].toIntOrNull() ?: 1 }
        DEX_FILES.forEachIndexed { index, name ->
            module.zipEntryMap.add(ByteInputSource(fileForCopies(name), "classes${lastDex + 1 + index}.dex"))
        }
        module.zipEntryMap.add(ByteInputSource(managedFiles(), MANAGED_ASSET))
        val manifest = module.androidManifest
        // Higher numbers start first. The game's other providers use 100 at most.
        addProvider(manifest, PROVIDER, "${manifest.packageName}.starryloader", exported = false)
            .getOrCreateAndroidAttribute("initOrder", INIT_ORDER).setValueAsDecimal(Int.MAX_VALUE)
        if (installer != null) {
            val lines = listOf(installer.packageName, installer.signerSha256, nativeVersion, managedVersion)
            module.zipEntryMap.add(ByteInputSource(lines.joinToString("\n").toByteArray(), APP_ASSET))
            addProvider(manifest, CHANNEL, channelAuthority(manifest.packageName), exported = true)
                .getOrCreateAndroidAttribute("process", PROCESS).valueAsString = ":starryloader"
        }
        manifest.refreshFull()
    }

    /** The native libraries go next to the game's own, in whichever APK holds them. */
    internal fun addLibraries(module: ApkModule) {
        val gameLibrary = module.zipEntryMap.getInputSource("$LIBRARY_FOLDER/libil2cpp.so") ?: return
        for (name in LIBRARIES) {
            val library = ByteInputSource(fileForCopies(name), "$LIBRARY_FOLDER/$name")
            library.method = gameLibrary.method
            module.zipEntryMap.add(library)
        }
    }

    private fun addProvider(manifest: AndroidManifestBlock, name: String, authority: String, exported: Boolean): ResXmlElement {
        val provider = manifest.applicationElement.newElement("provider")
        provider.getOrCreateAndroidAttribute("name", NAME).valueAsString = name
        provider.getOrCreateAndroidAttribute("authorities", AUTHORITIES).valueAsString = authority
        provider.getOrCreateAndroidAttribute("exported", EXPORTED).valueAsBoolean = exported
        return provider
    }
}
