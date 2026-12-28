package starry.patcher

/** A file that ships with the patcher. Those meant for copies have ".bin" added to their name. */
internal fun bundledFile(name: String): ByteArray =
    checkNotNull(PatchException::class.java.getResourceAsStream(name)) { "$name is missing from the patcher" }
        .use { it.readBytes() }

internal fun fileForCopies(name: String): ByteArray = bundledFile("$name.bin")
