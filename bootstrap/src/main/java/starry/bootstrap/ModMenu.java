package starry.bootstrap;

import android.app.Activity;
import android.app.Application;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.util.Log;
import android.view.ViewGroup;
import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

/**
 * Puts the mod menu over the game. It is made of Android views, so touching it never reaches the game. The managed code
 * decides what it shows.
 */
final class ModMenu implements Application.ActivityLifecycleCallbacks {

    private static final String TAG = "StarryLoader";
    private static final String GAME_ACTIVITY = "com.unity3d.player.UnityPlayerActivity";
    private static final Handler MAIN_THREAD = new Handler(Looper.getMainLooper());

    private static MenuView current;
    /** Kept for when Android makes the game's window again. The managed code only sends changes. */
    private static JSONArray buttons = new JSONArray();

    private Activity owner;

    static void install(Application application) {
        connect();
        application.registerActivityLifecycleCallbacks(new ModMenu());
    }

    private static native void connect();

    /** Returns false while the managed code isn't running. */
    private static native boolean send(String message);

    static boolean send(JSONObject message) {
        return send(message.toString());
    }

    /** Called by the managed code, on its own thread. */
    static void show(String content) {
        JSONObject message;
        try {
            message = new JSONObject(content);
            if (message.has("sound")) {
                // Waiting for the main thread would make the sound late.
                Sounds.handle(message.getJSONObject("sound"));
                return;
            }
        } catch (JSONException e) {
            Log.e(TAG, "[menu] unreadable content", e);
            return;
        }
        MAIN_THREAD.post(() -> {
            try {
                if (message.has("buttons")) {
                    buttons = message.getJSONArray("buttons");
                    showButtons();
                } else if (current != null) {
                    current.show(message);
                }
            } catch (JSONException e) {
                Log.e(TAG, "[menu] unreadable content", e);
            }
        });
    }

    private static void showButtons() throws JSONException {
        if (current != null) {
            current.showButtons(buttons);
        }
    }

    @Override
    public void onActivityResumed(Activity activity) {
        if (!activity.getClass().getName().equals(GAME_ACTIVITY)) {
            return;
        }
        if (owner != activity) {
            owner = activity;
            current = new MenuView(activity);
            activity.addContentView(current, new ViewGroup.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
            try {
                showButtons();
            } catch (JSONException e) {
                Log.e(TAG, "[menu] unreadable buttons", e);
            }
        }
        current.setButtonHidden(MenuButtonSetting.isHidden(activity));
        Sounds.resume();
    }

    @Override
    public void onActivityDestroyed(Activity activity) {
        if (owner == activity) {
            owner = null;
            current = null;
        }
    }

    @Override
    public void onActivityCreated(Activity activity, Bundle state) {
    }

    @Override
    public void onActivityStarted(Activity activity) {
    }

    @Override
    public void onActivityPaused(Activity activity) {
        if (owner == activity) {
            Sounds.pause();
        }
    }

    @Override
    public void onActivityStopped(Activity activity) {
    }

    @Override
    public void onActivitySaveInstanceState(Activity activity, Bundle state) {
    }
}
