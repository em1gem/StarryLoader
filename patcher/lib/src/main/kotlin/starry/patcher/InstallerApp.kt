package starry.patcher

/** The StarryLoader app that makes a copy. It is the only app that may change the copy's settings later. */
class InstallerApp(val packageName: String, val signerSha256: String)
