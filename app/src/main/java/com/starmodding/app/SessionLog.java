package com.starmodding.app;

import android.app.ActivityManager;
import android.app.ApplicationExitInfo;
import android.content.ContentValues;
import android.content.Context;
import android.net.Uri;
import android.os.Build;
import android.os.Environment;
import android.os.SystemClock;
import android.provider.MediaStore;

import java.io.BufferedReader;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.io.RandomAccessFile;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.text.SimpleDateFormat;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.Date;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Set;

final class SessionLog {
    private static final int STAMP = 23;
    private static boolean started;

    private static File file(Context context, String name) {
        return new File(context.getCodeCacheDir(), name);
    }

    static synchronized void start(Context context) {
        if (started) return;
        started = true;
        File log = file(context, "session-logcat.txt");
        log.delete();
        file(context, "session-mods.txt").delete();
        file(context, "session-errors.txt").delete();
        long since = System.currentTimeMillis()
                - (SystemClock.uptimeMillis() - android.os.Process.getStartUptimeMillis());
        try {
            Files.write(file(context, "session-start.txt").toPath(),
                    Long.toString(since).getBytes(StandardCharsets.UTF_8));
            file(context, "session-open.txt").createNewFile();
            new ProcessBuilder("logcat", "-v", "threadtime", "-v", "year", "-b", "main,system,crash",
                    "-T", epoch(since), "-f", log.getPath()).start();
        } catch (IOException e) {
            try {
                Files.write(log.toPath(), ("Could not record the Android log: " + e + "\n")
                        .getBytes(StandardCharsets.UTF_8));
            } catch (IOException ignored) {
                android.util.Log.e("StarModding", "Could not record the session", e);
            }
        }
    }

    private static String epoch(long millis) {
        return String.format(Locale.US, "%d.%03d", millis / 1000, millis % 1000);
    }

    private static long since(Context context) throws IOException {
        File start = file(context, "session-start.txt");
        if (!start.isFile()) throw new IOException("Start the game once first");
        return Long.parseLong(new String(Files.readAllBytes(start.toPath()), StandardCharsets.UTF_8).trim());
    }

    private static boolean gameRunning(Context context) {
        List<ActivityManager.RunningAppProcessInfo> processes =
                context.getSystemService(ActivityManager.class).getRunningAppProcesses();
        if (processes == null) return false;
        for (ActivityManager.RunningAppProcessInfo process : processes) {
            if (process.processName.endsWith(":game")) return true;
        }
        return false;
    }

    static synchronized void catchUp(Context context) {
        File open = file(context, "session-open.txt");
        if (!open.isFile() || gameRunning(context)) return;
        try {
            File log = file(context, "session-logcat.txt");
            Set<String> saved = new HashSet<>();
            String last = "";
            boolean complete = true;
            if (log.isFile()) {
                try (RandomAccessFile in = new RandomAccessFile(log, "r")) {
                    byte[] tail = new byte[(int) Math.min(in.length(), 262144)];
                    in.seek(in.length() - tail.length);
                    in.readFully(tail);
                    complete = tail.length == 0 || tail[tail.length - 1] == '\n';
                    for (String line : new String(tail, StandardCharsets.UTF_8).split("\n")) {
                        saved.add(line);
                        if (stamped(line)) last = line.substring(0, STAMP);
                    }
                }
            }
            java.lang.Process dump = new ProcessBuilder("logcat", "-d", "-v", "threadtime", "-v", "year",
                    "-b", "main,system,crash", "-T", epoch(since(context))).redirectErrorStream(true).start();
            try (BufferedReader in = new BufferedReader(
                    new InputStreamReader(dump.getInputStream(), StandardCharsets.UTF_8));
                 OutputStream out = new FileOutputStream(log, true)) {
                if (!complete) out.write('\n');
                String line;
                while ((line = in.readLine()) != null) {
                    if (!stamped(line) || saved.contains(line) || line.substring(0, STAMP).compareTo(last) < 0) {
                        continue;
                    }
                    out.write((line + "\n").getBytes(StandardCharsets.UTF_8));
                }
            }
            open.delete();
        } catch (IOException | RuntimeException e) {
            android.util.Log.e("StarModding", "Could not finish the session log", e);
        }
    }

    private static boolean stamped(String line) {
        return line.length() > STAMP && Character.isDigit(line.charAt(0)) && line.charAt(4) == '-';
    }

    static synchronized String export(Context context) throws IOException {
        catchUp(context);
        long since = since(context);
        SimpleDateFormat date = new SimpleDateFormat("yyyy-MM-dd HH:mm:ss", Locale.US);
        String name = "StarModding-log-"
                + new SimpleDateFormat("yyyyMMdd-HHmmss", Locale.US).format(new Date()) + ".txt";
        ContentValues values = new ContentValues();
        values.put(MediaStore.MediaColumns.DISPLAY_NAME, name);
        values.put(MediaStore.MediaColumns.MIME_TYPE, "text/plain");
        values.put(MediaStore.MediaColumns.RELATIVE_PATH, Environment.DIRECTORY_DOWNLOADS + "/StarModding");
        Uri target = context.getContentResolver().insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, values);
        if (target == null) throw new IOException("Could not create " + name);
        try (OutputStream out = context.getContentResolver().openOutputStream(target)) {
            write(out, "Star Modding " + BuildConfig.VERSION_NAME
                    + "\nDevice: " + Build.MANUFACTURER + " " + Build.MODEL + ", Android " + Build.VERSION.RELEASE
                    + "\nSession started: " + date.format(new Date(since))
                    + "\nDownloaded: " + date.format(new Date()) + "\n");
            write(out, "\n===== How the game closed =====\n");
            write(out, closed(context, since, date));
            section(out, context, "Loader status", "host.txt");
            section(out, context, "Load results", "results.txt");
            section(out, context, "Mod loader and mod log", "session-mods.txt");
            section(out, context, "Errors inside the game", "session-errors.txt");
            section(out, context, "Java crash", "crash.txt");
            section(out, context, "Android log", "session-logcat.txt");
        }
        return name;
    }

    private static String closed(Context context, long since, SimpleDateFormat date) {
        List<String> exits = new ArrayList<>();
        ActivityManager manager = context.getSystemService(ActivityManager.class);
        for (ApplicationExitInfo exit : manager.getHistoricalProcessExitReasons(null, 0, 16)) {
            if (exit.getTimestamp() < since || !exit.getProcessName().endsWith(":game")) continue;
            exits.add(date.format(new Date(exit.getTimestamp())) + " " + reason(exit.getReason())
                    + " (reason " + exit.getReason() + ", status " + exit.getStatus() + ") "
                    + exit.getDescription() + "\n" + CrashReport.full(exit));
        }
        if (!exits.isEmpty()) return String.join("\n", exits);
        return gameRunning(context)
                ? "The game was still running, so this log stops at the time it was downloaded\n"
                : "Android has no record of how it closed\n";
    }

    private static String reason(int reason) {
        List<Integer> crashes = Arrays.asList(ApplicationExitInfo.REASON_CRASH,
                ApplicationExitInfo.REASON_CRASH_NATIVE);
        if (crashes.contains(reason)) return "Crashed";
        if (reason == ApplicationExitInfo.REASON_ANR) return "Froze";
        if (reason == ApplicationExitInfo.REASON_LOW_MEMORY) return "Ran out of memory";
        if (reason == ApplicationExitInfo.REASON_USER_REQUESTED) return "Closed by you";
        if (reason == ApplicationExitInfo.REASON_EXIT_SELF) return "Exited";
        return "Closed";
    }

    private static void section(OutputStream out, Context context, String title, String name) throws IOException {
        File source = file(context, name);
        if (!source.isFile()) return;
        write(out, "\n===== " + title + " =====\n");
        Files.copy(source.toPath(), out);
        write(out, "\n");
    }

    private static void write(OutputStream out, String text) throws IOException {
        out.write(text.getBytes(StandardCharsets.UTF_8));
    }
}
