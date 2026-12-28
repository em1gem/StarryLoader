package starry.installer

import android.os.Bundle

class AboutActivity : Page() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        heading(getString(R.string.about))
        text(getString(R.string.privacy))
        for (name in assets.list(FOLDER).orEmpty().sorted()) {
            row(name.removeSuffix(".txt")) { show(name) }
        }
    }

    private fun show(name: String) = load({ assets.open("$FOLDER/$name").use { it.bufferedReader().readText() } }) {
        dialog(name.removeSuffix(".txt"), it).setPositiveButton(R.string.action_done, null).show()
    }

    private companion object {
        const val FOLDER = "licences"
    }
}
