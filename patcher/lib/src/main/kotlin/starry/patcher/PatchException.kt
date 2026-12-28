package starry.patcher

/** A problem the person running the patcher can understand and act on. */
class PatchException(message: String, cause: Throwable? = null) : Exception(message, cause)
