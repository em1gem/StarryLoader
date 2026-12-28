package starry.patcher

internal fun bundledFile(name: String): ByteArray =
    checkNotNull(PatchException::class.java.getResourceAsStream(name)) { "$name is missing from the patcher" }
        .use { it.readBytes() }
