package com.starmodding.app;

import android.content.Context;
import android.os.Environment;
import android.util.Log;

import java.io.File;
import java.io.IOException;
import java.io.InputStream;
import java.io.RandomAccessFile;
import java.nio.channels.FileLock;
import java.nio.file.Files;
import java.nio.file.StandardCopyOption;
import java.util.Arrays;
import java.util.concurrent.Executors;
import java.util.concurrent.ScheduledExecutorService;
import java.util.concurrent.TimeUnit;

final class Backup {
    private static final long MINUTES = 5;
    private static final String PARTIAL = ".part";

    private static ScheduledExecutorService timer;

    private final File root = new File(
            Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_DOWNLOADS), "StarModding");
    private final File latest = new File(root, "Backup");
    private final String time = String.valueOf(System.currentTimeMillis());
    private String error;

    static boolean allowed() {
        return Environment.isExternalStorageManager();
    }

    static synchronized void schedule(Context context) {
        if (timer != null) return;
        timer = Executors.newSingleThreadScheduledExecutor();
        timer.scheduleWithFixedDelay(() -> run(context), MINUTES, MINUTES, TimeUnit.MINUTES);
    }

    static synchronized void soon(Context context) {
        if (timer != null) timer.execute(() -> run(context));
    }

    static synchronized String run(Context context) {
        if (!allowed()) return null;
        try (RandomAccessFile file = new RandomAccessFile(new File(context.getFilesDir(), "backup.lock"), "rw");
             FileLock lock = file.getChannel().lock()) {
            Backup backup = new Backup();
            backup.sync(context);
            if (backup.error != null) Log.e("StarModding", "Backup failed: " + backup.error);
            return backup.error;
        } catch (IOException | RuntimeException e) {
            Log.e("StarModding", "Backup failed", e);
            return e.toString();
        }
    }

    private void sync(Context context) throws IOException {
        File external = context.getExternalFilesDir(null);
        if (external == null) throw new IOException("App storage is not available");
        File data = context.getDataDir();
        File savedExternal = new File(latest, "external");
        File savedData = new File(latest, "data");
        File restored = new File(context.getFilesDir(), "backup.ready");

        if (!restored.isFile()) {
            restore(savedExternal, external, "external");
            restore(savedData, data, "data");
            if (error != null) return;
            restored.createNewFile();
        }

        copyNew(external, savedExternal, "");
        copyNew(data, savedData, "");
        for (String mods : new String[]{"Mods", "DisabledMods"}) {
            setAside(new File(savedExternal, mods), new File(external, mods), "external/" + mods);
        }
    }

    private static boolean skipped(String path) {
        return path.equals("cache") || path.equals("code_cache") || path.equals("lib")
                || path.equals("files/game") || path.equals("files/update") || path.equals("files/.__override__")
                || path.equals("files/backup.lock") || path.equals("files/backup.ready")
                || path.endsWith(PARTIAL);
    }

    private void copyNew(File from, File to, String path) {
        if (skipped(path) || Files.isSymbolicLink(from.toPath())) return;
        if (from.isDirectory()) {
            File[] children = from.listFiles();
            if (children == null) return;
            for (File child : children) {
                String next = path.isEmpty() ? child.getName() : path + "/" + child.getName();
                copyNew(child, new File(to, child.getName()), next);
            }
        } else if (from.isFile()) {
            if (to.isFile() && to.length() == from.length() && to.lastModified() >= from.lastModified()) return;
            if (to.isFile() && to.length() > 0 && from.length() == 0) return;
            copy(from, to);
        }
    }

    private void restore(File from, File to, String path) {
        if (from.getName().endsWith(PARTIAL)) return;
        if (from.isDirectory()) {
            File[] children = from.listFiles();
            if (children == null) {
                error = "Could not read " + from;
                return;
            }
            for (File child : children) {
                restore(child, new File(to, child.getName()), path + "/" + child.getName());
            }
        } else if (from.isFile()) {
            if (!to.exists()) {
                copy(from, to);
            } else if (!same(from, to)) {
                copy(from, new File(new File(new File(root, "Previous"), time), path));
            }
        }
    }

    private void setAside(File saved, File live, String path) {
        if (saved.isDirectory()) {
            File[] children = saved.listFiles();
            if (children == null) return;
            for (File child : children) {
                setAside(child, new File(live, child.getName()), path + "/" + child.getName());
            }
            saved.delete();
        } else if (saved.isFile() && !live.exists()) {
            File target = new File(new File(new File(root, "Removed"), time), path);
            target.getParentFile().mkdirs();
            if (!saved.renameTo(target)) error = "Could not move " + saved;
        }
    }

    private boolean same(File first, File second) {
        if (first.length() != second.length()) return false;
        try (InputStream a = Files.newInputStream(first.toPath());
             InputStream b = Files.newInputStream(second.toPath())) {
            byte[] left = new byte[65536];
            byte[] right = new byte[65536];
            while (true) {
                int count = fill(a, left);
                if (count != fill(b, right)) return false;
                if (count == 0) return true;
                if (!Arrays.equals(left, right)) return false;
            }
        } catch (IOException e) {
            error = e.toString();
            return false;
        }
    }

    private static int fill(InputStream in, byte[] buffer) throws IOException {
        int total = 0;
        while (total < buffer.length) {
            int read = in.read(buffer, total, buffer.length - total);
            if (read == -1) break;
            total += read;
        }
        return total;
    }

    private void copy(File from, File to) {
        File temp = new File(to.getPath() + PARTIAL);
        try {
            to.getParentFile().mkdirs();
            long length = from.length();
            long modified = from.lastModified();
            Files.copy(from.toPath(), temp.toPath(), StandardCopyOption.REPLACE_EXISTING);
            if (from.length() == length && from.lastModified() == modified) {
                Files.move(temp.toPath(), to.toPath(),
                        StandardCopyOption.REPLACE_EXISTING, StandardCopyOption.ATOMIC_MOVE);
            }
        } catch (IOException e) {
            if (from.exists()) error = e.toString();
        } finally {
            temp.delete();
        }
    }
}
