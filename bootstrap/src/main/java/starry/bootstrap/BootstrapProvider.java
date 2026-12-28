package starry.bootstrap;

import android.app.Application;
import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.database.Cursor;
import android.net.Uri;
import android.util.Log;
import java.io.File;
import java.io.IOException;

/** Android creates providers before any activity, so this runs before Unity loads the game. */
public final class BootstrapProvider extends ContentProvider {

    private static final String TAG = "StarryLoader";

    @Override
    public boolean onCreate() {
        try {
            // .NET's cryptography only works if Java loads its library.
            System.loadLibrary("System.Security.Cryptography.Native.Android");
            System.loadLibrary("starry");
            hookEngine();
            ModMenu.install((Application) getContext().getApplicationContext());
        } catch (UnsatisfiedLinkError e) {
            Log.e(TAG, "[bootstrap] native library missing, starting without mods", e);
            return true;
        }
        // Takes seconds on the first launch, too long for the main thread. The engine thread waits for it.
        new Thread(this::unpack, "StarryUnpack").start();
        return true;
    }

    private void unpack() {
        Context context = getContext();
        String managedDir = null;
        try {
            managedDir = ManagedFiles.unpack(context).getPath();
            Log.i(TAG, "[bootstrap] .NET files ready");
        } catch (IOException e) {
            Log.e(TAG, "[bootstrap] .NET files could not be unpacked, starting without mods", e);
        }
        File dataDir = new File(context.getExternalFilesDir(null), "StarryLoader");
        setDirectories(managedDir, context.getApplicationInfo().nativeLibraryDir, dataDir.getPath());
    }

    private static native void hookEngine();

    /** Must be called exactly once. A null managed directory means that .NET cannot start. */
    private static native void setDirectories(String managedDir, String nativeDir, String dataDir);

    @Override
    public Cursor query(Uri uri, String[] projection, String selection, String[] args, String sortOrder) {
        return null;
    }

    @Override
    public String getType(Uri uri) {
        return null;
    }

    @Override
    public Uri insert(Uri uri, ContentValues values) {
        return null;
    }

    @Override
    public int delete(Uri uri, String selection, String[] args) {
        return 0;
    }

    @Override
    public int update(Uri uri, ContentValues values, String selection, String[] args) {
        return 0;
    }
}
