package starry.installer

import android.content.Intent
import android.net.Uri
import android.text.InputType
import android.widget.EditText
import android.widget.FrameLayout
import java.io.File
import java.io.IOException
import rikka.shizuku.Shizuku
import starry.patcher.PatchException
import starry.patcher.SigningKey
import starry.patcher.sha256

class CopyActivity : CopyPage() {

    private var password = CharArray(0)

    private val shizukuAnswer = Shizuku.OnRequestPermissionResultListener { _, _ ->
        if (ShizukuInstaller.isReady()) InstallMethod.choose(this, InstallMethod.SHIZUKU)
        refresh()
    }

    override fun onResume() {
        super.onResume()
        Shizuku.addRequestPermissionResultListener(shizukuAnswer)
        if (!isFinishing) refresh()
    }

    override fun onPause() {
        Shizuku.removeRequestPermissionResultListener(shizukuAnswer)
        super.onPause()
    }

    override fun refresh() {
        content.removeAllViews()
        heading(getString(R.string.copy_options))
        if (game.isSupported) {
            row(getString(R.string.repair), getString(R.string.repair_detail)) {
                InstallJob.start(this, game, repair = true)
                startActivity(Intent(this, JobActivity::class.java))
                finish()
            }
        }
        row(getString(R.string.start_without_mods)) {
            load({ CopyChannel.tryWith(this, game) { it.startWithoutMods() } }) {
                if (it == null) toast(getString(R.string.copy_unreachable))
                else startActivity(packageManager.getLaunchIntentForPackage(game.copyPackage))
            }
        }
        row(getString(R.string.install_method), getString(InstallMethod.chosen(this).title)) { chooseMethod() }
        row(getString(R.string.back_up_key), getString(R.string.back_up_key_detail)) { backUpKey() }
        row(getString(R.string.restore_key)) { open(Intent.ACTION_OPEN_DOCUMENT, "*/*", RESTORE_KEY) }
        row(getString(R.string.uninstall), getString(R.string.uninstall_detail), warning = true) {
            startActivity(Intent(Intent.ACTION_DELETE, Uri.parse("package:${game.copyPackage}")))
            finish()
        }
    }

    private fun chooseMethod() {
        val names = InstallMethod.entries.map { getString(it.title) }.toTypedArray()
        dialog(getString(R.string.install_method)).setMessage(null)
            .setSingleChoiceItems(names, InstallMethod.chosen(this).ordinal) { dialog, index ->
                dialog.dismiss()
                val method = InstallMethod.entries[index]
                when {
                    method == InstallMethod.ANDROID || ShizukuInstaller.isReady() -> InstallMethod.choose(this, method)
                    ShizukuInstaller.isRunning() -> Shizuku.requestPermission(0)
                    else -> toast(getString(R.string.shizuku_missing))
                }
                refresh()
            }
            .show()
    }

    private fun backUpKey() = askForPassword(R.string.back_up_key, R.string.new_password) {
        if (it.size < MIN_PASSWORD) {
            toast(getString(R.string.password_short, MIN_PASSWORD))
        } else {
            password = it
            open(Intent.ACTION_CREATE_DOCUMENT, "application/x-pkcs12", BACK_UP_KEY)
        }
    }

    private fun open(action: String, type: String, request: Int) {
        val intent = Intent(action).addCategory(Intent.CATEGORY_OPENABLE).setType(type)
        if (request == BACK_UP_KEY) intent.putExtra(Intent.EXTRA_TITLE, "starryloader-key.p12")
        @Suppress("DEPRECATION")
        startActivityForResult(intent, request)
    }

    @Deprecated("Deprecated in Java")
    override fun onActivityResult(requestCode: Int, resultCode: Int, data: Intent?) {
        val file = data?.data ?: return
        if (requestCode == BACK_UP_KEY) {
            val chosen = password
            load({ withKeyFile { draft -> export(draft, file, chosen) } }) { toast(it) }
        } else {
            askForPassword(R.string.restore_key, R.string.backup_password) { typed ->
                load({ withKeyFile { draft -> restore(draft, file, typed) } }) { toast(it) }
            }
        }
    }

    private fun export(draft: File, target: Uri, password: CharArray): String {
        PhoneKey.loadOrCreate(this).save(draft, password)
        checkNotNull(contentResolver.openOutputStream(target, "wt")).use { output -> draft.inputStream().use { it.copyTo(output) } }
        return getString(R.string.key_backed_up)
    }

    private fun restore(draft: File, source: Uri, password: CharArray): String {
        checkNotNull(contentResolver.openInputStream(source)).use { input -> draft.outputStream().use { input.copyTo(it) } }
        val key = SigningKey.load(draft, password)
        val current = PhoneKey.loadOrCreate(this).certificate.sha256()
        val copies = InstalledGame.findAll(this).mapNotNull { it.copy }
        if (key.certificate.sha256() != current && copies.any { it.signerSha256 == current }) {
            return getString(R.string.key_in_use)
        }
        PhoneKey.save(this, key)
        return getString(R.string.key_restored)
    }

    /** Lends [action] a private file for a key, and deletes it afterwards. */
    private fun withKeyFile(action: (File) -> String): String {
        val draft = File(noBackupFilesDir, "key-transfer.p12")
        return try {
            action(draft)
        } catch (e: IOException) {
            // Java also reports a wrong password this way.
            getString(R.string.key_unreadable)
        } catch (e: PatchException) {
            getString(R.string.key_unreadable)
        } finally {
            draft.delete()
        }
    }

    private fun askForPassword(title: Int, hint: Int, onEntered: (CharArray) -> Unit) {
        val field = EditText(this)
        field.setHint(hint)
        field.inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_VARIATION_PASSWORD
        val margin = resources.getDimensionPixelSize(R.dimen.margin)
        val frame = FrameLayout(this).apply {
            setPadding(margin, 0, margin, 0)
            addView(field)
        }
        dialog(getString(title)).setView(frame)
            .setPositiveButton(R.string.action_continue) { _, _ -> onEntered(field.text.toString().toCharArray()) }
            .setNegativeButton(R.string.action_cancel, null)
            .show()
    }

    private companion object {
        const val BACK_UP_KEY = 1
        const val RESTORE_KEY = 2
        const val MIN_PASSWORD = 8
    }
}
