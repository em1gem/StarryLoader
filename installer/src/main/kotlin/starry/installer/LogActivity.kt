package starry.installer

import android.os.Bundle
import android.widget.TextView

/** The log of the last game start. */
class LogActivity : CopyPage() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        if (!isFinishing) refresh()
    }

    override fun refresh() = load({ CopyChannel.tryWith(this, game) { it.log() } }) { log ->
        content.removeAllViews()
        heading(getString(R.string.log))
        if (log.isNullOrEmpty()) {
            text(getString(R.string.no_log), muted = true)
        } else {
            text(getString(R.string.log_bugs))
            button(R.string.action_copy_log) { copyText(log) }
            add<TextView>(R.layout.log) { it.text = log }
            scrollToEnd()
        }
    }
}
