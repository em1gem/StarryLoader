package starry.bootstrap;

import android.media.AudioAttributes;
import android.media.SoundPool;
import android.util.Log;
import java.io.File;
import java.util.HashMap;
import java.util.Map;
import org.json.JSONException;
import org.json.JSONObject;

/** Plays the mods' sounds, because the game's engine can only play its own. */
final class Sounds {

    private static final int MAX_AT_ONCE = 16;

    private static final SoundPool POOL = new SoundPool.Builder()
            .setMaxStreams(MAX_AT_ONCE)
            .setAudioAttributes(new AudioAttributes.Builder()
                    .setUsage(AudioAttributes.USAGE_GAME)
                    .setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION)
                    .build())
            .build();

    /** From the managed code's numbers to those of the pool. */
    private static final Map<Integer, Integer> SAMPLES = new HashMap<>();
    private static final Map<Integer, File> LOADING = new HashMap<>();

    static {
        POOL.setOnLoadCompleteListener((pool, sample, status) -> finishLoading(sample, status));
    }

    private Sounds() {
    }

    static synchronized void handle(JSONObject message) throws JSONException {
        int id = message.getInt("id");
        if (message.has("file")) {
            File file = new File(message.getString("file"));
            int sample = POOL.load(file.getPath(), 1);
            SAMPLES.put(id, sample);
            LOADING.put(sample, file);
            return;
        }
        Integer sample = SAMPLES.get(id);
        if (sample != null) {
            float volume = (float) message.getDouble("volume");
            POOL.play(sample, volume, volume, 0, 0, (float) message.getDouble("pitch"));
        }
    }

    static void pause() {
        POOL.autoPause();
    }

    static void resume() {
        POOL.autoResume();
    }

    private static synchronized void finishLoading(int sample, int status) {
        File file = LOADING.remove(sample);
        if (file != null && !file.delete()) {
            Log.w("StarryLoader", "[sound] could not delete " + file);
        }
        if (status != 0) {
            Log.e("StarryLoader", "[sound] Android can't read a mod's sound. Use WAV, OGG or MP3.");
        }
    }
}
