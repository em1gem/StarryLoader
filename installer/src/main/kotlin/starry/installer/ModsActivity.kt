package starry.installer

import android.content.Intent
import android.net.Uri
import java.io.IOException
import starry.patcher.ModFile
import starry.patcher.PatchException

class ModsActivity : CopyPage() {

    private var mods = emptyList<InstalledMod>()

    override fun onResume() {
        super.onResume()
        if (!isFinishing) refresh()
    }

    override fun refresh() = load({ CopyChannel.tryWith(this, game) { it.state() } }) { state ->
        mods = state?.mods.orEmpty()
        content.removeAllViews()
        heading(getString(R.string.mods))
        if (mods.isEmpty()) text(getString(R.string.no_mods), muted = true)
        for (mod in mods) {
            val detail = when {
                mod.info == null -> getString(R.string.not_a_mod)
                mod.failed && mod.enabled -> getString(R.string.mod_failed)
                else -> getString(R.string.mod_detail, mod.info.version, mod.info.author)
            }
            val warning = mod.info == null || (mod.failed && mod.enabled)
            switchRow(mod.name, detail, mod.enabled, warning, onClick = { askToRemove(mod) }) { on ->
                change { it.setEnabled(mod, on) }
            }
        }
        button(R.string.action_add_mod, filled = true) {
            @Suppress("DEPRECATION")
            startActivityForResult(
                Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("*/*"), PICK_MOD,
            )
        }
        if (mods.isNotEmpty()) text(getString(R.string.mods_restart), muted = true)
    }

    private fun askToRemove(mod: InstalledMod) {
        dialog(mod.name, mod.info?.let { getString(R.string.mod_detail, it.version, it.author) })
            .setPositiveButton(R.string.action_remove) { _, _ -> change { it.remove(mod) } }
            .setNegativeButton(R.string.action_cancel, null)
            .show()
    }

    @Deprecated("Deprecated in Java")
    override fun onActivityResult(requestCode: Int, resultCode: Int, data: Intent?) {
        val file = data?.data ?: return
        load({ read(file) }) { (dll, info, problem) ->
            if (dll != null && info != null) askToAdd(dll, info) else toast(problem.orEmpty())
        }
    }

    private fun read(file: Uri): Triple<ByteArray?, ModFile?, String?> = try {
        val dll = checkNotNull(contentResolver.openInputStream(file)).use { it.readNBytes(MAX_MOD_BYTES + 1) }
        if (dll.size > MAX_MOD_BYTES) throw PatchException(getString(R.string.mod_too_large))
        Triple(dll, ModFile.read(dll), null)
    } catch (e: PatchException) {
        Triple(null, null, e.message)
    } catch (e: IOException) {
        Triple(null, null, getString(R.string.error_unknown, e.message))
    }

    private fun askToAdd(dll: ByteArray, info: ModFile) {
        val old = mods.find { it.info?.id == info.id }
        val message = buildString {
            append(getString(R.string.mod_detail, info.version, info.author))
            old?.info?.let { append('\n').append(getString(R.string.mod_replaces, it.version)) }
            append("\n\n").append(getString(R.string.mod_warning))
            append("\n\n").append(getString(R.string.mod_bugs, info.author))
        }
        dialog(getString(R.string.add_mod_title, info.name), message)
            .setPositiveButton(R.string.action_add) { _, _ -> change { it.addMod(info, dll, old) } }
            .setNegativeButton(R.string.action_cancel, null)
            .show()
    }

    private companion object {
        const val PICK_MOD = 1
        const val MAX_MOD_BYTES = 100 shl 20
    }
}
