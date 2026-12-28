package starry.installer

import android.app.Activity
import android.app.AlertDialog
import android.content.ClipData
import android.content.ClipboardManager
import android.os.Bundle
import android.view.View
import android.view.WindowManager
import android.widget.Button
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.Switch
import android.widget.TextView
import android.widget.Toast
import java.util.concurrent.Executors
import starry.patcher.GameEdition

/** A screen made of rows, built again whenever something changes. */
abstract class Page : Activity() {

    protected lateinit var content: LinearLayout
        private set

    /** For everything that talks to a copy. One thread, so quick changes arrive in order. */
    private val background = Executors.newSingleThreadExecutor()

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.page)
        content = findViewById(R.id.content)
    }

    override fun onDestroy() {
        background.shutdown()
        super.onDestroy()
    }

    /** Runs [work] in the background, and [done] with its result if this screen is still there. */
    protected fun <T> load(work: () -> T, done: (T) -> Unit = {}) {
        background.execute {
            val result = work()
            runOnUiThread { if (!isDestroyed) done(result) }
        }
    }

    protected fun heading(text: CharSequence) = add<TextView>(R.layout.heading) { it.text = text }

    protected fun text(text: CharSequence, muted: Boolean = false) = add<TextView>(R.layout.text) {
        it.text = text
        if (muted) it.setTextColor(getColor(R.color.text_muted))
    }

    protected fun row(title: CharSequence, detail: CharSequence? = null, warning: Boolean = false, onClick: (() -> Unit)?) =
        add<View>(R.layout.row) { fill(it, title, detail, warning, onClick) }

    protected fun switchRow(
        title: CharSequence,
        detail: CharSequence?,
        on: Boolean,
        warning: Boolean = false,
        onClick: (() -> Unit)? = null,
        onSwitch: (Boolean) -> Unit,
    ) = add<View>(R.layout.row) { row ->
        val switch = row.findViewById<Switch>(R.id.row_switch)
        fill(row, title, detail, warning, onClick ?: { switch.toggle() })
        switch.visibility = View.VISIBLE
        switch.contentDescription = title
        switch.isChecked = on
        switch.setOnCheckedChangeListener { _, checked -> onSwitch(checked) }
    }

    protected fun button(text: Int, filled: Boolean = false, onClick: () -> Unit) =
        add<Button>(if (filled) R.layout.button_filled else R.layout.button_outlined) {
            it.setText(text)
            it.setOnClickListener { onClick() }
        }

    protected fun <T : View> add(layout: Int, setUp: (T) -> Unit): T {
        @Suppress("UNCHECKED_CAST")
        val view = layoutInflater.inflate(layout, content, false) as T
        setUp(view)
        content.addView(view)
        return view
    }

    private fun fill(row: View, title: CharSequence, detail: CharSequence?, warning: Boolean, onClick: (() -> Unit)?) {
        row.findViewById<TextView>(R.id.row_title).text = title
        val detailView = row.findViewById<TextView>(R.id.row_detail)
        detailView.text = detail
        detailView.visibility = if (detail == null) View.GONE else View.VISIBLE
        if (warning) detailView.setTextColor(getColor(R.color.warning))
        if (onClick == null) row.background = null else row.setOnClickListener { onClick() }
    }

    protected fun dialog(title: CharSequence, message: CharSequence? = null): AlertDialog.Builder =
        AlertDialog.Builder(this).setTitle(title).setMessage(message)

    protected fun toast(text: CharSequence) = Toast.makeText(this, text, Toast.LENGTH_LONG).show()

    protected fun copyText(text: CharSequence) {
        getSystemService(ClipboardManager::class.java)
            .setPrimaryClip(ClipData.newPlainText(getString(R.string.app_name), text))
        toast(getString(R.string.copied))
    }

    protected fun keepScreenOn(on: Boolean) {
        val flag = WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON
        if (on) window.addFlags(flag) else window.clearFlags(flag)
    }

    protected fun scrollToEnd() = findViewById<ScrollView>(R.id.scroll).let { it.post { it.fullScroll(View.FOCUS_DOWN) } }
}

/** A screen about one edition's copy. The edition comes with the intent. */
abstract class CopyPage : Page() {

    protected lateinit var game: InstalledGame
        private set

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        val edition = GameEdition.valueOf(checkNotNull(intent.getStringExtra(EDITION)))
        val found = InstalledGame.find(this, edition)
        if (found == null) finish() else game = found
    }

    /** Does something with the copy, then shows its new state. */
    protected fun change(action: (CopyChannel) -> Unit) = load({ CopyChannel.tryWith(this, game, action) }) {
        if (it == null) toast(getString(R.string.copy_unreachable))
        refresh()
    }

    protected abstract fun refresh()

    companion object {
        const val EDITION = "edition"
    }
}
