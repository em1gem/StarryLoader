package starry.bootstrap;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.content.pm.PackageManager;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import android.os.ParcelFileDescriptor;
import java.io.BufferedReader;
import java.io.File;
import java.io.FileNotFoundException;
import java.io.IOException;
import java.io.InputStreamReader;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.stream.Collectors;

/**
 * Lets the StarryLoader app manage this copy. It can deliver code, so it only answers the app that made the copy. It runs
 * in a process of its own, so that the app can use it without starting the game.
 */
public final class AppChannel extends ContentProvider {

    private static final String APP_ASSET = "starryloader/app.txt";

    @Override
    public boolean onCreate() {
        return true;
    }

    @Override
    public Bundle call(String method, String arg, Bundle extras) {
        try {
            List<String> app = requireApp();
            CopyFiles files = new CopyFiles(getContext());
            switch (method) {
                case "state":
                    return state(files, app);
                case "setMenuButtonHidden":
                    MenuButtonSetting.setHidden(getContext(), Boolean.parseBoolean(arg));
                    break;
                case "setModEnabled":
                    files.setModEnabled(arg, extras.getBoolean("on"));
                    break;
                case "removeMod":
                    files.removeMod(arg);
                    break;
                case "startWithoutMods":
                    files.startWithoutMods();
                    break;
                case "forgetCrashes":
                    files.forgetCrashes();
                    break;
                case "beginTransfer":
                    files.beginTransfer();
                    break;
                case "removeAssemblies":
                    files.removeAssemblies();
                    break;
                case "finishAssemblies":
                    files.finishAssemblies(arg);
                    break;
                case "finishMod":
                    files.finishMod(arg, extras.getString("replaces"));
                    break;
                case "finishLoader":
                    ManagedFiles.update(getContext(), files.transferred("managed.zip"), arg);
                    break;
                default:
                    throw new UnsupportedOperationException(method);
            }
            return Bundle.EMPTY;
        } catch (IOException e) {
            throw new IllegalStateException(e);
        }
    }

    private Bundle state(CopyFiles files, List<String> app) throws IOException {
        Bundle state = new Bundle();
        state.putString("native", app.get(2));
        String update = ManagedFiles.updateVersion(getContext());
        state.putString("managed", update != null ? update : app.get(3));
        state.putString("assemblies", files.assemblies());
        state.putStringArray("mods", files.mods());
        state.putStringArray("disabled", files.disabledMods());
        state.putStringArray("failed", files.failedMods());
        return state;
    }

    @Override
    public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        try {
            requireApp();
        } catch (IOException e) {
            throw new IllegalStateException(e);
        }
        CopyFiles files = new CopyFiles(getContext());
        List<String> path = uri.getPathSegments();
        switch (path.get(0)) {
            case "transfer":
                return ParcelFileDescriptor.open(files.transferred(path.get(1)), ParcelFileDescriptor.parseMode("wt"));
            case "mods":
                return readOnly(files.mod(path.get(1)));
            case "log":
                return readOnly(files.log());
            default:
                throw new FileNotFoundException(uri.toString());
        }
    }

    private static ParcelFileDescriptor readOnly(File file) throws FileNotFoundException {
        return ParcelFileDescriptor.open(file, ParcelFileDescriptor.MODE_READ_ONLY);
    }

    /** Names can be taken by any app, so the signing certificate has to match as well. Returns the lines about the app. */
    private List<String> requireApp() throws IOException {
        Context context = getContext();
        String caller = getCallingPackage();
        try (BufferedReader reader = new BufferedReader(
                new InputStreamReader(context.getAssets().open(APP_ASSET), StandardCharsets.UTF_8))) {
            List<String> lines = reader.lines().collect(Collectors.toList());
            if (!lines.get(0).equals(caller) || !context.getPackageManager()
                    .hasSigningCertificate(caller, bytes(lines.get(1)), PackageManager.CERT_INPUT_SHA256)) {
                throw new SecurityException(caller + " did not make this copy");
            }
            return lines;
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
