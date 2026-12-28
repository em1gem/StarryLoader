package starry.bootstrap;

import android.content.Context;
import android.content.pm.PackageManager;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.nio.file.Files;
import java.security.DigestInputStream;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.zip.ZipEntry;
import java.util.zip.ZipInputStream;

/**
 * The .NET assemblies. The runtime can only load them from real files, so they are unpacked once per install. The app can
 * replace them with newer ones until the copy is installed again.
 */
final class ManagedFiles {

    private static final String ASSET = "starryloader/managed.zip";

    private ManagedFiles() {
    }

    static File unpack(Context context) throws IOException {
        File root = new File(context.getNoBackupFilesDir(), "starryloader");
        String version = updateVersion(context);
        File current = new File(root, "managed-" + installTime(context) + (version == null ? "" : "-" + version));
        if (current.isDirectory()) {
            return current;
        }
        CopyFiles.delete(root);
        // Renamed when complete, so an interrupted launch cannot leave half a runtime behind.
        File partial = new File(root, "partial");
        if (!partial.mkdirs()) {
            throw new IOException("Could not create " + partial);
        }
        try (ZipInputStream zip = new ZipInputStream(version == null
                ? context.getAssets().open(ASSET) : Files.newInputStream(updateFile(context, version).toPath()))) {
            for (ZipEntry entry = zip.getNextEntry(); entry != null; entry = zip.getNextEntry()) {
                write(zip, new File(partial, new File(entry.getName()).getName()));
            }
        }
        if (!partial.renameTo(current)) {
            throw new IOException("Could not rename " + partial);
        }
        return current;
    }

    /** The version of the files that the app sent, or null if the copy still uses the ones it was installed with. */
    static String updateVersion(Context context) throws IOException {
        String[] names = updates(context).list();
        String prefix = installTime(context) + "-";
        for (String name : names == null ? new String[0] : names) {
            if (name.startsWith(prefix)) {
                return name.substring(prefix.length());
            }
        }
        return null;
    }

    /** Takes over a new managed.zip. Its version is its SHA-256, which shows that it arrived whole. */
    static void update(Context context, File zip, String version) throws IOException {
        File folder = updates(context);
        CopyFiles.delete(folder);
        Files.createDirectories(folder.toPath());
        File partial = new File(folder, "partial");
        MessageDigest digest = sha256();
        try (InputStream input = new DigestInputStream(Files.newInputStream(zip.toPath()), digest)) {
            write(input, partial);
        }
        if (!hex(digest.digest()).equals(version) || !partial.renameTo(updateFile(context, version))) {
            partial.delete();
            throw new IOException("The update did not arrive whole");
        }
        zip.delete();
    }

    private static File updates(Context context) {
        return new File(context.getNoBackupFilesDir(), "starryloader-update");
    }

    private static File updateFile(Context context, String version) throws IOException {
        return new File(updates(context), installTime(context) + "-" + version);
    }

    private static long installTime(Context context) throws IOException {
        try {
            return context.getPackageManager().getPackageInfo(context.getPackageName(), 0).lastUpdateTime;
        } catch (PackageManager.NameNotFoundException e) {
            throw new IOException(e);
        }
    }

    private static MessageDigest sha256() {
        try {
            return MessageDigest.getInstance("SHA-256");
        } catch (NoSuchAlgorithmException e) {
            throw new AssertionError(e);
        }
    }

    private static String hex(byte[] bytes) {
        StringBuilder text = new StringBuilder();
        for (byte b : bytes) {
            text.append(String.format("%02x", b));
        }
        return text.toString();
    }

    private static void write(InputStream input, File file) throws IOException {
        byte[] buffer = new byte[64 * 1024];
        try (OutputStream output = new FileOutputStream(file)) {
            for (int read = input.read(buffer); read != -1; read = input.read(buffer)) {
                output.write(buffer, 0, read);
            }
        }
    }
}
