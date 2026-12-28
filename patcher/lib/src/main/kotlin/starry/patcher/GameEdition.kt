package starry.patcher

/** The game builds StarryLoader accepts. Each is a separate app with its own signing certificate. */
enum class GameEdition(
    val packageName: String,
    val displayName: String,
    val signerSha256: String,
    val versionCodes: Set<Int>,
    val unityVersion: String,
) {
    FREE(
        "com.hazegames.fractalspace",
        "Fractal Space",
        "f0bce043c42e7baf68117c4f35ac1c6ec6a0c8f059f59512a0cd821e83c1d2da",
        setOf(303130),
        "6000.3.27f1",
    ),
    HD(
        "com.hazegames.fractalspacetv",
        "Fractal Space HD",
        "d5e32fb0912ac17bb906dcbc63855b184c96a2c430e750a9b491092556d177ef",
        setOf(347589),
        "6000.3.27f1",
    ),
    ;

    companion object {
        fun ofPackage(packageName: String): GameEdition? = entries.find { it.packageName == packageName }
    }
}

/** Copies made on the phone and on a PC have different keys, so they need different package names. */
enum class CopyKind(private val packageSuffix: String, private val labelSuffix: String) {
    PLAYER(".starry", " (Starry)"),
    DEVELOPER(".starry.dev", " (Starry Dev)"),
    ;

    fun packageName(edition: GameEdition) = edition.packageName + packageSuffix

    fun label(edition: GameEdition) = edition.displayName + labelSuffix
}
