package starry.installer

import android.content.Intent

sealed interface JobState {
    data object Idle : JobState

    data class Working(val message: String, val percent: Int) : JobState

    /** Android is asking the user. [prompt] opens its dialog. */
    data class NeedsConfirmation(val prompt: Intent) : JobState

    data class Finished(val copyPackage: String) : JobState

    data class Failed(val message: String, val details: String, val needsPermission: Boolean = false) : JobState
}
