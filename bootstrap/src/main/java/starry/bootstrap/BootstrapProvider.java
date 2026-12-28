package starry.bootstrap;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.database.Cursor;
import android.net.Uri;
import android.util.Log;

/** Android creates providers before any activity, so this runs before Unity loads the game. */
public final class BootstrapProvider extends ContentProvider {

    @Override
    public boolean onCreate() {
        try {
            System.loadLibrary("starry");
        } catch (UnsatisfiedLinkError e) {
            Log.e("StarryLoader", "[bootstrap] native library missing, starting without mods", e);
        }
        return true;
    }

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
