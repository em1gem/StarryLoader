package starry.bootstrap;

import android.content.Context;
import java.io.File;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.StandardCopyOption;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Set;

/** What the app changes in StarryLoader's folder. The managed code reads the same files when the game starts. */
final class CopyFiles {

    private final File root;
    private final File transfer;
    private final File assemblies;
    private final File mods;

    CopyFiles(Context context) {
        root = new File(context.getExternalFilesDir(null), "StarryLoader");
        transfer = new File(root, "transfer");
        assemblies = new File(root, "interop");
        mods = new File(root, "Mods");
    }

    /** New files arrive in a folder of their own, so an interrupted transfer changes nothing. */
    void beginTransfer() throws IOException {
        delete(transfer);
        Files.createDirectories(transfer.toPath());
    }

    File transferred(String name) {
        return child(transfer, name);
    }

    /** Which game version and generator the assemblies came from, or null if there are none from the app. */
    String assemblies() throws IOException {
        File source = new File(assemblies, "source.txt");
        return source.exists() ? read(source) : null;
    }

    void removeAssemblies() {
        delete(assemblies);
    }

    void finishAssemblies(String source) throws IOException {
        Files.write(new File(transfer, "source.txt").toPath(), source.getBytes(StandardCharsets.UTF_8));
        delete(assemblies);
        move(transfer, assemblies);
    }

    String[] mods() {
        String[] names = mods.list((folder, name) -> name.endsWith(".dll"));
        return names == null ? new String[0] : names;
    }

    File mod(String name) {
        return child(mods, name);
    }

    void finishMod(String name, String replaces) throws IOException {
        File target = mod(name);
        Files.createDirectories(mods.toPath());
        if (replaces != null) {
            Files.deleteIfExists(mod(replaces).toPath());
        }
        move(transferred(name), target);
    }

    void removeMod(String name) throws IOException {
        Files.deleteIfExists(mod(name).toPath());
    }

    String[] disabledMods() throws IOException {
        return lines("disabled-mods").toArray(new String[0]);
    }

    String[] failedMods() throws IOException {
        return lines("failed-mods").toArray(new String[0]);
    }

    void setModEnabled(String id, boolean enabled) throws IOException {
        Set<String> disabled = new LinkedHashSet<>(lines("disabled-mods"));
        if (enabled ? disabled.remove(id) : disabled.add(id)) {
            Files.write(new File(root, "disabled-mods").toPath(), disabled);
        }
    }

    void startWithoutMods() throws IOException {
        Files.createDirectories(root.toPath());
        new File(root, "without-mods-once").createNewFile();
    }

    void forgetCrashes() throws IOException {
        Files.deleteIfExists(new File(root, "startup-crashes").toPath());
    }

    File log() {
        return new File(root, "Latest.log");
    }

    private List<String> lines(String name) throws IOException {
        File file = new File(root, name);
        return file.exists() ? Files.readAllLines(file.toPath()) : List.of();
    }

    /** A name from outside must not lead out of the folder. */
    private static File child(File folder, String name) {
        if (name.isEmpty() || name.startsWith(".") || name.contains("/")) {
            throw new IllegalArgumentException(name);
        }
        return new File(folder, name);
    }

    private static String read(File file) throws IOException {
        return new String(Files.readAllBytes(file.toPath()), StandardCharsets.UTF_8);
    }

    private static void move(File from, File to) throws IOException {
        Files.move(from.toPath(), to.toPath(), StandardCopyOption.REPLACE_EXISTING);
    }

    static void delete(File file) {
        File[] children = file.listFiles();
        if (children != null) {
            for (File child : children) {
                delete(child);
            }
        }
        file.delete();
    }
}
