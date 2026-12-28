package starry.bootstrap;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.content.pm.PackageManager;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import java.io.BufferedReader;
import java.io.IOException;
import java.io.InputStreamReader;
import java.nio.charset.StandardCharsets;

/**
 * Lets the StarryLoader app change settings in this copy. Only the app that made the copy may do that. It runs in a
 * process of its own, so that a setting can change without starting the game.
 */
public final class SettingsProvider extends ContentProvider {

    private static final String INSTALLER_ASSET = "starryloader/installer.txt";

    @Override
    public boolean onCreate() {
        return true;
    }

    @Override
    public Bundle call(String method, String arg, Bundle extras) {
        Context context = getContext();
        try {
            requireInstaller(context);
            if (!method.equals("setMenuButtonHidden")) {
                throw new UnsupportedOperationException(method);
            }
            MenuButtonSetting.setHidden(context, Boolean.parseBoolean(arg));
            return Bundle.EMPTY;
        } catch (IOException e) {
            throw new IllegalStateException(e);
        }
    }

    /** Names can be taken by any app, so the signing certificate has to match as well. */
    private void requireInstaller(Context context) throws IOException {
        String caller = getCallingPackage();
        try (BufferedReader reader = new BufferedReader(new InputStreamReader(
                context.getAssets().open(INSTALLER_ASSET), StandardCharsets.UTF_8))) {
            String packageName = reader.readLine();
            byte[] certificate = bytes(reader.readLine());
            if (!packageName.equals(caller) || !context.getPackageManager()
                    .hasSigningCertificate(caller, certificate, PackageManager.CERT_INPUT_SHA256)) {
                throw new SecurityException(caller + " did not make this copy");
            }
        }
    }

    private static byte[] bytes(String hex) {
        byte[] result = new byte[hex.length() / 2];
        for (int i = 0; i < result.length; i++) {
            result[i] = (byte) Integer.parseInt(hex.substring(2 * i, 2 * i + 2), 16);
        }
        return result;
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
