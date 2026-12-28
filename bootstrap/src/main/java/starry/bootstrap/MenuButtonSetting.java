package starry.bootstrap;

import android.content.Context;
import java.io.File;
import java.io.IOException;

/** Whether the mod menu's button is hidden. A file, because the app's setting arrives in another process than the game's. */
final class MenuButtonSetting {

    private MenuButtonSetting() {
    }

    static boolean isHidden(Context context) {
        return file(context).exists();
    }

    static void setHidden(Context context, boolean hidden) throws IOException {
        File file = file(context);
        if (hidden) {
            file.createNewFile();
        } else if (file.exists() && !file.delete()) {
            throw new IOException("Could not delete " + file);
        }
    }

    private static File file(Context context) {
        return new File(context.getNoBackupFilesDir(), "starryloader-menu-button-hidden");
    }
}
