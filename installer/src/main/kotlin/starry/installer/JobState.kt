package starry.installer

import android.content.Intent

enum class Stage(val title: Int) {
    CHECK(R.string.stage_check),
    PATCH(R.string.stage_patch),
    INSTALL(R.string.stage_install),
    PREPARE(R.string.stage_prepare),
}

sealed interface JobState {
    data object Idle : JobState

    /** [percent] is about the [current] stage, and null when Android does the work. */
    data class Working(val stages: List<Stage>, val current: Stage, val percent: Int?) : JobState

    /** Android is asking the player. [prompt] opens its dialog. */
    data class NeedsConfirmation(val prompt: Intent) : JobState

    data class Finished(val copyPackage: String) : JobState

    data class Failed(val message: String, val details: String, val help: JobFailure.Help) : JobState
}
