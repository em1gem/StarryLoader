package starry.installer

import android.app.Activity
import android.content.ClipData
import android.content.ClipboardManager
import android.content.Intent
import android.net.Uri
import android.os.Bundle
import android.provider.Settings
import android.text.SpannableStringBuilder
import android.text.Spanned
import android.text.style.TextAppearanceSpan
import android.view.View
import android.view.WindowManager
import android.widget.Button
import android.widget.ProgressBar
import android.widget.RadioButton
import android.widget.RadioGroup
import android.widget.Switch
import android.widget.TextView
import android.widget.Toast
import java.util.concurrent.Executors

class MainActivity : Activity() {

    private lateinit var editions: RadioGroup
    private lateinit var primary: Button
    private lateinit var launch: Button
    private lateinit var secondary: Button
    private lateinit var progress: ProgressBar
    private lateinit var status: TextView
    private lateinit var menuButton: Switch

    // One thread, so quick changes arrive in order.
    private val settingsThread = Executors.newSingleThreadExecutor()
    private var games: List<InstalledGame> = emptyList()
    private var shownPrompt: Intent? = null

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_main)
        editions = findViewById(R.id.editions)
        primary = findViewById(R.id.primary)
        launch = findViewById(R.id.launch)
        secondary = findViewById(R.id.secondary)
        progress = findViewById(R.id.progress)
        status = findViewById(R.id.status)
        menuButton = findViewById(R.id.menu_button)
        menuButton.isChecked = !MenuButtonSwitch.isHidden(this)
        menuButton.setOnCheckedChangeListener { _, visible -> setMenuButtonHidden(!visible) }
        editions.setOnCheckedChangeListener { _, _ -> render(InstallJob.state) }
    }

    override fun onResume() {
        super.onResume()
        refreshGames()
        InstallJob.listener = ::onState
        onState(InstallJob.state)
    }

    override fun onDestroy() {
        settingsThread.shutdown()
        super.onDestroy()
    }

    override fun onPause() {
        InstallJob.listener = null
        super.onPause()
    }

    private fun onState(state: JobState) {
        if (state is JobState.Finished) refreshGames()
        render(state)
        if (state is JobState.NeedsConfirmation && state.prompt !== shownPrompt) {
            shownPrompt = state.prompt
            startActivity(state.prompt)
        }
    }

    private fun refreshGames() {
        val selected = selectedGame()?.edition
        games = InstalledGame.findAll(this)
        editions.removeAllViews()
        games.forEachIndexed { index, game ->
            val button = layoutInflater.inflate(R.layout.edition_row, editions, false) as RadioButton
            button.id = index + 1
            button.text = describe(game)
            editions.addView(button)
        }
        val index = games.indexOfFirst { it.edition == selected }.coerceAtLeast(0)
        if (games.isNotEmpty()) editions.check(index + 1)
    }

    private fun describe(game: InstalledGame): CharSequence {
        val detail = if (game.copy == null) R.string.edition_ready else R.string.edition_has_copy
        return SpannableStringBuilder(game.edition.displayName)
            .append("\n")
            .append(
                getString(detail, game.versionName),
                TextAppearanceSpan(this, R.style.EditionDetail),
                Spanned.SPAN_EXCLUSIVE_EXCLUSIVE,
            )
    }

    private fun selectedGame(): InstalledGame? = games.getOrNull(editions.checkedRadioButtonId - 1)

    private fun render(state: JobState) {
        val game = selectedGame()
        val running = InstallJob.isRunning
        for (i in 0 until editions.childCount) editions.getChildAt(i).isEnabled = !running
        keepScreenOn(running)

        primary.show(!running && game != null)
        primary.setText(if (game?.copy == null) R.string.action_install else R.string.action_update)
        primary.setOnClickListener { game?.let { InstallJob.start(this, it) } }
        // Once there is a copy, playing it is the main thing to do and updating comes second.
        emphasize(primary, state is JobState.NeedsConfirmation || game?.copy == null)
        launch.show(!running && game?.copy != null)
        launch.setOnClickListener {
            game?.let { startActivity(packageManager.getLaunchIntentForPackage(it.copyPackage)) }
        }
        menuButton.show(!running && games.any { it.copy != null })
        progress.show(state is JobState.Working)
        status.show(state != JobState.Idle || game == null)

        when (state) {
            JobState.Idle -> {
                if (game == null) status.setText(R.string.no_game)
                secondary.show(false)
            }
            is JobState.Working -> {
                status.text = state.message
                progress.progress = state.percent
                showSecondary(R.string.action_cancel) { InstallJob.cancel(this) }
            }
            is JobState.NeedsConfirmation -> {
                status.setText(R.string.step_confirm)
                primary.show(true)
                primary.setText(R.string.action_open_prompt)
                primary.setOnClickListener { startActivity(state.prompt) }
                showSecondary(R.string.action_cancel) { InstallJob.cancel(this) }
            }
            is JobState.Finished -> {
                status.setText(R.string.done)
                secondary.show(false)
            }
            is JobState.Failed -> {
                status.text = state.message
                if (state.needsPermission) {
                    showSecondary(R.string.action_allow) { openInstallPermission() }
                } else {
                    showSecondary(R.string.action_copy_details) { copyDetails(state.details) }
                }
            }
        }
    }

    private fun setMenuButtonHidden(hidden: Boolean) {
        MenuButtonSwitch.setHidden(this, hidden)
        val copies = games.filter { it.copy != null }
        settingsThread.execute {
            val unreached = copies.filterNot { MenuButtonSwitch.send(applicationContext, it) }
            if (unreached.isNotEmpty()) runOnUiThread {
                val names = unreached.joinToString { it.edition.displayName }
                Toast.makeText(this, getString(R.string.menu_button_unreached, names), Toast.LENGTH_LONG).show()
            }
        }
    }

    private fun emphasize(button: Button, filled: Boolean) {
        button.setBackgroundResource(if (filled) R.drawable.button_filled else R.drawable.button_outlined)
        button.setTextColor(getColor(if (filled) R.color.on_accent else R.color.text))
    }

    private fun showSecondary(text: Int, action: () -> Unit) {
        secondary.show(true)
        secondary.setText(text)
        secondary.setOnClickListener { action() }
    }

    private fun openInstallPermission() {
        startActivity(Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:$packageName")))
    }

    private fun copyDetails(details: String) {
        getSystemService(ClipboardManager::class.java)
            .setPrimaryClip(ClipData.newPlainText(getString(R.string.app_name), details))
        Toast.makeText(this, R.string.details_copied, Toast.LENGTH_SHORT).show()
    }

    private fun keepScreenOn(on: Boolean) {
        val flag = WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON
        if (on) window.addFlags(flag) else window.clearFlags(flag)
    }

    private fun View.show(visible: Boolean) {
        visibility = if (visible) View.VISIBLE else View.GONE
    }
}
