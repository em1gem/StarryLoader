package starry.bootstrap;

import android.content.Context;
import android.content.pm.PackageManager;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.util.zip.ZipEntry;
import java.util.zip.ZipInputStream;

/** The .NET assemblies. The runtime can only load them from real files, so they are unpacked once per install. */
final class ManagedFiles {

    private static final String ASSET = "starryloader/managed.zip";

    private ManagedFiles() {
    }

    static File unpack(Context context) throws IOException {
        File root = new File(context.getNoBackupFilesDir(), "starryloader");
        File current = new File(root, "managed-" + installTime(context));
        if (current.isDirectory()) {
            return current;
        }
        delete(root);
        // Renamed when complete, so an interrupted launch cannot leave half a runtime behind.
        File partial = new File(root, "partial");
        if (!partial.mkdirs()) {
            throw new IOException("Could not create " + partial);
        }
        try (ZipInputStream zip = new ZipInputStream(context.getAssets().open(ASSET))) {
            for (ZipEntry entry = zip.getNextEntry(); entry != null; entry = zip.getNextEntry()) {
                write(zip, new File(partial, new File(entry.getName()).getName()));
            }
        }
        if (!partial.renameTo(current)) {
            throw new IOException("Could not rename " + partial);
        }
        return current;
    }

    private static long installTime(Context context) throws IOException {
        try {
            return context.getPackageManager().getPackageInfo(context.getPackageName(), 0).lastUpdateTime;
        } catch (PackageManager.NameNotFoundException e) {
            throw new IOException(e);
        }
    }

    private static void write(InputStream input, File file) throws IOException {
        byte[] buffer = new byte[64 * 1024];
        try (OutputStream output = new FileOutputStream(file)) {
            for (int read = input.read(buffer); read != -1; read = input.read(buffer)) {
                output.write(buffer, 0, read);
            }
        }
    }

    private static void delete(File file) {
        File[] children = file.listFiles();
        if (children != null) {
            for (File child : children) {
                delete(child);
            }
        }
        file.delete();
    }
}
