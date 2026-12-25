package com.starmodding.app;

import android.content.Context;

import org.json.JSONException;
import org.json.JSONObject;

import java.io.File;
import java.io.FileInputStream;
import java.io.FileNotFoundException;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.StandardCopyOption;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.ArrayList;
import java.util.Iterator;
import java.util.List;

final class Payload {
    interface Progress {
        void update(int done, int total);
    }

    private static File root(Context context) {
        return new File(context.getFilesDir(), "update");
    }

    private static JSONObject current(Context context) {
        File file = new File(root(context), "current.json");
        if (!file.isFile()) return null;
        try {
            JSONObject state = new JSONObject(new String(Files.readAllBytes(file.toPath()), StandardCharsets.UTF_8));
            if (state.getInt("build") <= BuildConfig.VERSION_CODE) return null;
            return BuildConfig.SHELL.equals(state.getString("shell")) ? state : null;
        } catch (IOException | JSONException e) {
            return null;
        }
    }

    static int build(Context context) {
        JSONObject state = current(context);
        return state == null ? BuildConfig.VERSION_CODE : state.optInt("build", BuildConfig.VERSION_CODE);
    }

    static long stamp(Context context) {
        JSONObject state = current(context);
        return state == null ? 0 : state.optLong("changed");
    }

    private static File overlay(Context context, JSONObject state, String path) {
        return new File(new File(root(context), state.optString("folder")), path);
    }

    static InputStream open(Context context, String path) throws IOException {
        JSONObject state = current(context);
        if (state != null) {
            JSONObject files = state.optJSONObject("files");
            if (files == null || !files.has(path)) throw new FileNotFoundException(path);
            File file = overlay(context, state, path);
            if (file.isFile()) return new FileInputStream(file);
        }
        return context.getAssets().open(path);
    }

    static String[] list(Context context, String folder) throws IOException {
        JSONObject state = current(context);
        if (state == null) return context.getAssets().list(folder);
        List<String> names = new ArrayList<>();
        JSONObject files = state.optJSONObject("files");
        for (Iterator<String> keys = files.keys(); keys.hasNext(); ) {
            String path = keys.next();
            if (path.startsWith(folder + "/")) names.add(path.substring(folder.length() + 1));
        }
        return names.toArray(new String[0]);
    }

    static boolean differs(Context context, JSONObject manifest) throws IOException, JSONException {
        JSONObject files = manifest.getJSONObject("files");
        for (String folder : new String[]{"libs", "runtime"}) {
            String[] installed = list(context, folder);
            if (installed == null) continue;
            for (String name : installed) {
                if (!files.has(folder + "/" + name)) return true;
            }
        }
        for (Iterator<String> keys = files.keys(); keys.hasNext(); ) {
            String path = keys.next();
            String installed;
            try (InputStream in = open(context, path)) {
                installed = hash(in);
            } catch (FileNotFoundException e) {
                return true;
            }
            if (!installed.equals(files.getString(path))) return true;
        }
        return false;
    }

    static void apply(Context context, JSONObject manifest, String base, Progress progress)
            throws IOException, JSONException {
        JSONObject old = current(context);
        JSONObject files = manifest.getJSONObject("files");
        String folder = "files-" + manifest.getInt("build") + "-" + System.currentTimeMillis();
        File target = new File(root(context), folder);
        List<String> missing = new ArrayList<>();

        for (Iterator<String> keys = files.keys(); keys.hasNext(); ) {
            String path = keys.next();
            String wanted = files.getString(path);
            try (InputStream in = context.getAssets().open(path)) {
                if (hash(in).equals(wanted)) continue;
            } catch (FileNotFoundException ignored) {
            }
            File file = new File(target, path);
            file.getParentFile().mkdirs();
            File previous = old == null ? null : overlay(context, old, path);
            if (previous != null && previous.isFile() && hash(previous).equals(wanted)) {
                Files.copy(previous.toPath(), file.toPath());
            } else {
                missing.add(path);
            }
        }

        int done = 0;
        for (String path : missing) {
            progress.update(done, missing.size());
            String wanted = files.getString(path);
            File file = new File(target, path);
            File shared = new File(new File(root(context), "downloads"), wanted);
            if (!shared.isFile() || !hash(shared).equals(wanted)) {
                shared.getParentFile().mkdirs();
                HttpURLConnection connection = Updater.open(base + wanted);
                try (InputStream in = connection.getInputStream()) {
                    Files.copy(in, shared.toPath(), StandardCopyOption.REPLACE_EXISTING);
                } finally {
                    connection.disconnect();
                }
                if (!hash(shared).equals(wanted)) throw new IOException(path + " was damaged while downloading");
            }
            Files.copy(shared.toPath(), file.toPath(), StandardCopyOption.REPLACE_EXISTING);
            done++;
        }

        save(context, manifest, folder, System.currentTimeMillis());
        clean(context, folder);
    }

    static void skip(Context context, JSONObject manifest) throws IOException, JSONException {
        JSONObject old = current(context);
        save(context, manifest, old == null ? "none" : old.getString("folder"), old == null ? 0 : old.optLong("changed"));
    }

    private static void save(Context context, JSONObject manifest, String folder, long changed)
            throws IOException, JSONException {
        JSONObject state = new JSONObject()
                .put("build", manifest.getInt("build"))
                .put("shell", manifest.getString("shell"))
                .put("files", manifest.getJSONObject("files"))
                .put("folder", folder)
                .put("changed", changed);
        root(context).mkdirs();
        File temp = new File(root(context), "current.tmp");
        try (OutputStream out = Files.newOutputStream(temp.toPath())) {
            out.write(state.toString().getBytes(StandardCharsets.UTF_8));
        }
        Files.move(temp.toPath(), new File(root(context), "current.json").toPath(),
                StandardCopyOption.REPLACE_EXISTING, StandardCopyOption.ATOMIC_MOVE);
    }

    static void prune(Context context) {
        if (new File(root(context), "current.json").isFile() && current(context) == null) {
            delete(root(context));
        }
    }

    private static void clean(Context context, String keep) {
        File[] entries = root(context).listFiles();
        if (entries == null) return;
        for (File entry : entries) {
            if (entry.isDirectory() && !entry.getName().equals(keep)) delete(entry);
        }
    }

    private static void delete(File file) {
        File[] children = file.listFiles();
        if (children != null) {
            for (File child : children) delete(child);
        }
        file.delete();
    }

    private static String hash(File file) throws IOException {
        try (InputStream in = new FileInputStream(file)) {
            return hash(in);
        }
    }

    private static String hash(InputStream in) throws IOException {
        try {
            MessageDigest digest = MessageDigest.getInstance("SHA-256");
            byte[] buffer = new byte[65536];
            int read;
            while ((read = in.read(buffer)) != -1) digest.update(buffer, 0, read);
            StringBuilder out = new StringBuilder();
            for (byte value : digest.digest()) out.append(String.format("%02x", value & 0xFF));
            return out.toString();
        } catch (NoSuchAlgorithmException e) {
            throw new IOException(e);
        }
    }
}
