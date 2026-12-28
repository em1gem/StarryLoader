package starry.installer;

import android.os.ParcelFileDescriptor;

interface IShellInstaller {
    int create(String packageName, long totalBytes) = 1;
    void write(int session, String name, long size, in ParcelFileDescriptor apk) = 2;
    void commit(int session) = 3;
    void abandon(int session) = 4;
    /** The number is fixed by Shizuku. */
    void destroy() = 16777114;
}
