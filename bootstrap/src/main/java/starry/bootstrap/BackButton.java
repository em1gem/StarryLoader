package starry.bootstrap;

import android.annotation.TargetApi;
import android.app.Activity;
import android.os.Build;
import android.window.OnBackInvokedCallback;
import android.window.OnBackInvokedDispatcher;

/** Takes the back button from the game while the menu is open. */
@TargetApi(Build.VERSION_CODES.TIRAMISU)
final class BackButton {

    private BackButton() {
    }

    /** Returns what gives it back. */
    static Runnable take(Activity activity, Runnable action) {
        OnBackInvokedDispatcher dispatcher = activity.getOnBackInvokedDispatcher();
        OnBackInvokedCallback callback = action::run;
        dispatcher.registerOnBackInvokedCallback(OnBackInvokedDispatcher.PRIORITY_OVERLAY, callback);
        return () -> dispatcher.unregisterOnBackInvokedCallback(callback);
    }
}
