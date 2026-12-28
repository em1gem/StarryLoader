# Android developer verification

Rules checked on 2026-12-28. They are still changing, so check the official pages again before each release.

## Where it applies

- Since 30 September 2026: installs from participating stores in Brazil, Indonesia, Singapore and Thailand.
- In 2027: a global rollout starts with seven stores (Google Play, Galaxy Store, Honor, Oppo, Xiaomi, Transsion, Vivo).
- Later in 2027: gradually all countries and all install sources. Google tells other stores to be ready by 1 March 2027. No exact date is given for apps installed from a file.
- Until then, Google says the rules do not apply to sideloaded apps.
- Certified devices with Android 8 or newer are covered.

## Installing an unregistered app once it applies

**Advanced flow**, set up once per phone:

1. Turn on Developer options.
2. In Settings > System > Developer options, turn on "Allow apps from unverified developers". Menu names can differ by phone brand.
3. Follow the checks, which include a question about whether someone is telling you to do this, and restarting the phone.
4. Wait 24 hours, then confirm with a fingerprint, face or PIN.
5. Allow it for seven days or indefinitely.
6. When installing, tap "Install anyway".

If the advanced flow is turned off again, updates to unregistered apps fail unless they are installed with ADB.

**ADB** installs do not need verification or the 24-hour wait. Shizuku is reported to work the same way, but Google does not document it.

## Registering the installer

- An app is registered by package name and the SHA-256 of its signing certificate. Google asks for an APK signed with that key as proof.
- Full account: identity check and a one-time $25 fee.
- Limited distribution account: free, no government ID, at most 50 devices. That is too few for a public release. It can be upgraded to a full account later.
- Google's pages don't say how apps are treated that another app makes and installs on the phone, as StarryLoader does.
- A lost signing key means the package can no longer be registered with it.

## Detecting a block

Android 16 QPR2 (API 36.1) adds `PackageInstaller.EXTRA_DEVELOPER_VERIFICATION_FAILURE_REASON`, sent with `STATUS_FAILURE_ABORTED`. The reasons are unknown (0), no network (1) and developer blocked (2).

Google does not document what an installer receives on older versions. There, an aborted or blocked install can only be described as possibly caused by verification.

## Sources

- https://developer.android.com/developer-verification
- https://developer.android.com/developer-verification/guides
- https://developer.android.com/developer-verification/guides/faq
- https://developer.android.com/developer-verification/guides/distributor-resources
- https://developer.android.com/developer-verification/guides/limited-distribution
- https://developer.android.com/developer-verification/guides/android-developer-console
- https://developer.android.com/reference/android/content/pm/PackageInstaller
- https://support.google.com/android/answer/17588095
- https://support.google.com/android/answer/17065026
