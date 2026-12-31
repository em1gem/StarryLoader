package starry.installer

import android.content.Intent
import android.view.View
import android.widget.RadioButton
import android.widget.RadioGroup
import android.widget.TextView
import starry.patcher.GameEdition

class MainActivity : Page() {

    private class Copy(val state: CopyState?, val outdated: Set<CopyPart>)

    private var games = emptyList<InstalledGame>()
    private var selected: GameEdition? = null

    /** What is known about the copies. Missing until they have answered. */
    private val copies = mutableMapOf<GameEdition, Copy>()

    override fun onResume() {
        super.onResume()
        if (InstallJob.state != JobState.Idle) startActivity(Intent(this, JobActivity::class.java))
        games = InstalledGame.findAll(this)
        if (games.none { it.edition == selected }) {
            val last = Preferences.of(this).getString(LAST_EDITION, null)
            selected = (games.find { it.edition.name == last } ?: games.find { it.copy != null } ?: games.firstOrNull())?.edition
        }
        render()
        for (game in games.filter { it.copy != null }) {
            load({ describe(game) }) {
                copies[game.edition] = it
                render()
            }
        }
    }

    private fun describe(game: InstalledGame): Copy {
        val state = CopyChannel.tryWith(this, game) { it.state() }
        return Copy(state, CopyPart.outdated(this, game, state))
    }

    private fun render() {
        content.removeAllViews()
        add<View>(R.layout.logo) {}
        if (games.isEmpty()) text(getString(R.string.no_game))
        add<RadioGroup>(R.layout.editions) { group ->
            for (game in games) group.addView(editionRow(group, game))
        }
        games.find { it.edition == selected }?.let(::renderGame)
        row(getString(R.string.about), onClick = { open(AboutActivity::class.java) })
        add<TextView>(R.layout.footer) { it.setText(R.string.unofficial) }
    }

    private fun editionRow(group: RadioGroup, game: InstalledGame): RadioButton {
        val button = layoutInflater.inflate(R.layout.edition_row, group, false) as RadioButton
        button.id = View.generateViewId()
        button.text = game.edition.displayName
        button.isChecked = game.edition == selected
        button.setOnClickListener {
            selected = game.edition
            Preferences.of(this).edit().putString(LAST_EDITION, game.edition.name).apply()
            render()
        }
        return button
    }

    private fun renderGame(game: InstalledGame) {
        val copy = copies[game.edition]
        if (!game.isSupported) text(getString(R.string.unsupported, game.versionName))
        if (game.copy == null) {
            if (game.isSupported) button(R.string.action_make, filled = true) { explainBugs(game) }
            return
        }
        val outdated = game.isSupported && copy != null && copy.outdated.isNotEmpty()
        if (outdated) button(R.string.action_update, filled = true) { startJob(game) }
        button(R.string.action_play, filled = !outdated) {
            startActivity(packageManager.getLaunchIntentForPackage(game.copyPackage))
        }
        if (copy?.state != null) {
            val on = copy.state.mods.count { it.enabled }
            row(getString(R.string.mods), getString(R.string.mods_on, on, copy.state.mods.size)) { open(ModsActivity::class.java, game) }
            row(getString(R.string.log)) { open(LogActivity::class.java, game) }
        }
        row(getString(R.string.copy_options)) { open(CopyActivity::class.java, game) }
        switchRow(getString(R.string.menu_button), null, !MenuButton.isHidden(this)) { setMenuButtonHidden(!it) }
    }

    private fun explainBugs(game: InstalledGame) {
        dialog(getString(R.string.bugs_title), getString(R.string.bugs))
            .setPositiveButton(R.string.action_continue) { _, _ -> startJob(game) }
            .setNegativeButton(R.string.action_cancel, null)
            .show()
    }

    private fun startJob(game: InstalledGame) {
        InstallJob.start(this, game)
        open(JobActivity::class.java)
    }

    private fun open(page: Class<*>, game: InstalledGame? = null) =
        startActivity(Intent(this, page).putExtra(CopyPage.EDITION, game?.edition?.name))

    private fun setMenuButtonHidden(hidden: Boolean) {
        MenuButton.setHidden(this, hidden)
        for (game in games.filter { it.copy != null }) {
            load({ CopyChannel.tryWith(this, game) { it.sendMenuButton() } }) {
                if (it == null) toast(getString(R.string.menu_button_unreached, game.edition.displayName))
            }
        }
    }

    private companion object {
        const val LAST_EDITION = "last edition"
    }
}
