package starry.patcher.cli

import java.io.File
import kotlin.system.exitProcess
import starry.patcher.CopyKind
import starry.patcher.GameCode
import starry.patcher.GamePatcher
import starry.patcher.PatchException
import starry.patcher.SigningKey

private const val USAGE = """Usage: patcher <folder with the game's APKs> <output folder> <key file> [folder for the generator's input]"""

// The key only signs development copies on this PC. File permissions protect it, not this password.
private val KEY_PASSWORD = "starry".toCharArray()

fun main(args: Array<String>) {
    if (args.size !in 3..4) {
        System.err.println(USAGE)
        exitProcess(2)
    }
    val files = args.map(::File)
    val (input, output, keyFile) = files
    try {
        val apks = input.listFiles { file -> file.extension == "apk" }.orEmpty().sortedBy { it.name }
        val base = apks.find { it.name == "base.apk" } ?: throw PatchException("No base.apk found in $input.")
        val edition = GamePatcher.editionOf(base)
        val patcher = GamePatcher(edition, CopyKind.DEVELOPER, loadOrCreateKey(keyFile), installer = null)
        apks.forEach { apk ->
            println("Checking ${apk.name}")
            patcher.check(apk)
        }
        files.getOrNull(3)?.let { GameCode.extract(apks, edition, it) }
        apks.forEach { apk ->
            println("Patching ${apk.name}")
            patcher.patch(apk, File(output, apk.name))
        }
        println("Done: ${CopyKind.DEVELOPER.packageName(edition)} in $output")
    } catch (e: PatchException) {
        System.err.println(e.message)
        exitProcess(1)
    }
}

private fun loadOrCreateKey(file: File): SigningKey =
    if (file.exists()) {
        SigningKey.load(file, KEY_PASSWORD)
    } else {
        SigningKey.generate().also { it.save(file, KEY_PASSWORD) }
    }
