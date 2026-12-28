package starry.patcher

/** The StarryLoader app that makes a copy. It is the only app that may reach the copy later. */
class InstallerApp(val packageName: String, val signerSha256: String)
