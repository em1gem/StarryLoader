package starry.installer

import android.content.Intent
import android.net.Uri
import android.provider.Settings
import android.widget.ProgressBar

/** Shows what [InstallJob] is doing, and how it ended. */
class JobActivity : Page() {

    private var shownPrompt: Intent? = null
    private var shown: JobState? = null
    private var progress: ProgressBar? = null

    override fun onResume() {
        super.onResume()
        InstallJob.listener = ::render
        render(InstallJob.state)
    }

    override fun onPause() {
        InstallJob.listener = null
        super.onPause()
    }

    @Deprecated("Deprecated in Java")
    override fun onBackPressed() {
        if (InstallJob.isRunning) moveTaskToBack(true) else leave()
    }

    private fun render(state: JobState) {
        val before = shown
        shown = state
        if (state is JobState.Working && before is JobState.Working && state.copy(percent = before.percent) == before) {
            // Building the page again would swallow a tap on Cancel.
            progress?.let { show(it, state.percent) }
            return
        }
        keepScreenOn(InstallJob.isRunning)
        content.removeAllViews()
        when (state) {
            JobState.Idle -> finish()
            is JobState.Working -> {
                heading(getString(R.string.working))
                for (stage in state.stages) {
                    val mark = when {
                        stage < state.current -> R.string.stage_done
                        stage == state.current -> R.string.stage_current
                        else -> R.string.stage_waiting
                    }
                    text(getString(mark, getString(stage.title)), muted = stage != state.current)
                }
                progress = add<ProgressBar>(R.layout.progress) { show(it, state.percent) }
                text(getString(R.string.keep_open), muted = true)
                button(R.string.action_cancel) { InstallJob.cancel() }
            }
            is JobState.NeedsConfirmation -> {
                heading(getString(R.string.confirm))
                button(R.string.action_open_prompt, filled = true) { startActivity(state.prompt) }
                button(R.string.action_cancel) { InstallJob.cancel() }
                if (state.prompt !== shownPrompt) {
                    shownPrompt = state.prompt
                    startActivity(state.prompt)
                }
            }
            is JobState.Finished -> {
                heading(getString(R.string.ready))
                button(R.string.action_play, filled = true) {
                    leave()
                    startActivity(packageManager.getLaunchIntentForPackage(state.copyPackage))
                }
                button(R.string.action_done) { leave() }
            }
            is JobState.Failed -> renderFailure(state)
        }
    }

    private fun show(bar: ProgressBar, percent: Int?) {
        bar.isIndeterminate = percent == null
        bar.progress = percent ?: 0
    }

    private fun renderFailure(state: JobState.Failed) {
        heading(state.message)
        when (state.help) {
            JobFailure.Help.NONE -> Unit
            JobFailure.Help.INSTALL_PERMISSION -> button(R.string.action_allow, filled = true) {
                startActivity(Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:$packageName")))
            }
            JobFailure.Help.VERIFICATION -> button(R.string.action_steps, filled = true) {
                dialog(getString(R.string.verification_title), getString(R.string.verification_steps))
                    .setPositiveButton(R.string.action_done, null).show()
            }
        }
        button(R.string.action_copy_details) { copyText(state.details) }
        button(R.string.action_back) { leave() }
    }

    private fun leave() {
        InstallJob.clear()
        finish()
    }
}
