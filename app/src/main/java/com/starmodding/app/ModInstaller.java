package com.starmodding.app;

import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.ArrayList;
import java.util.Enumeration;
import java.util.Iterator;
import java.util.List;
import java.util.Locale;
import java.util.zip.ZipEntry;
import java.util.zip.ZipFile;

final class ModInstaller {
    static int install(InputStream source, File cache, File mods) throws IOException, JSONException {
        File temp = File.createTempFile("mod", ".zip", cache);
        try {
            try (InputStream in = source; OutputStream out = new FileOutputStream(temp)) {
                copy(in, out);
            }
            try (ZipFile zip = new ZipFile(temp)) {
                return extractAll(zip, cache, mods);
            }
        } finally {
            temp.delete();
        }
    }

    private static int extractAll(ZipFile zip, File cache, File mods) throws IOException, JSONException {
        List<String> roots = new ArrayList<>();
        Enumeration<? extends ZipEntry> entries = zip.entries();
        while (entries.hasMoreElements()) {
            String name = entries.nextElement().getName();
            String lower = name.toLowerCase(Locale.ROOT);
            if (lower.startsWith("__macosx/")) continue;
            if (lower.equals("manifest.json") || lower.endsWith("/manifest.json")) {
                roots.add(name.substring(0, name.length() - "manifest.json".length()));
            }
        }
        roots.sort((a, b) -> Integer.compare(a.length(), b.length()));

        List<String> done = new ArrayList<>();
        for (String root : roots) {
            if (done.stream().anyMatch(root::startsWith)) continue;
            install(zip, root, cache, mods);
            done.add(root);
        }
        if (done.isEmpty()) throw new IOException("No manifest.json in this zip");
        return done.size();
    }

    private static void install(ZipFile zip, String root, File cache, File mods) throws IOException, JSONException {
        ZipEntry manifest = null;
        Enumeration<? extends ZipEntry> search = zip.entries();
        while (search.hasMoreElements()) {
            ZipEntry entry = search.nextElement();
            if (entry.getName().equalsIgnoreCase(root + "manifest.json")) manifest = entry;
        }
        JSONObject json;
        try (InputStream in = zip.getInputStream(manifest)) {
            json = parse(in);
        }
        String id = field(json, "UniqueID");
        if (id == null) throw new IOException("Manifest has no UniqueID");
        String folder = id.replaceAll("[^A-Za-z0-9._-]", "_");
        if (folder.startsWith(".")) throw new IOException("Invalid UniqueID");

        File staging = new File(cache, "staging");
        delete(staging);
        String limit = staging.getCanonicalPath() + File.separator;
        Enumeration<? extends ZipEntry> entries = zip.entries();
        while (entries.hasMoreElements()) {
            ZipEntry entry = entries.nextElement();
            if (entry.isDirectory() || !entry.getName().startsWith(root)) continue;
            File target = new File(staging, entry.getName().substring(root.length()));
            if (!target.getCanonicalPath().startsWith(limit)) throw new IOException("Unsafe path in zip");
            target.getParentFile().mkdirs();
            try (InputStream in = zip.getInputStream(entry); OutputStream out = new FileOutputStream(target)) {
                copy(in, out);
            }
        }

        File destination = new File(mods, folder);
        delete(destination);
        mods.mkdirs();
        copyTree(staging, destination);
        delete(staging);
    }

    // Makes the staged folders the only mods that are on. Old mods are switched off, not removed.
    static String useOnly(List<File> staged, File mods, File disabled) throws IOException, JSONException {
        mods.mkdirs();
        disabled.mkdirs();
        for (Info old : scan(mods, true)) move(old.folder, disabled);
        int added = 0;
        StringBuilder problems = new StringBuilder();
        for (File source : staged) {
            Info fresh = read(source, true);
            String folder = fresh.id == null ? "" : fresh.id.replaceAll("[^A-Za-z0-9._-]", "_");
            if (folder.isEmpty() || folder.startsWith(".")) {
                problems.append("\nSkipped ").append(fresh.name).append(": no usable UniqueID");
                continue;
            }
            File destination = new File(mods, folder);
            // keep the settings from the copy this one replaces
            byte[] config = null;
            for (Info old : scan(disabled, false)) {
                if (!fresh.id.equalsIgnoreCase(old.id)) continue;
                File file = new File(old.folder, "config.json");
                if (file.isFile()) config = Files.readAllBytes(file.toPath());
                delete(old.folder);
            }
            if (destination.exists()) {
                problems.append("\nTwo copies of ").append(fresh.name).append(", used the last one");
                delete(destination);
                added--;
            }
            copyTree(source, destination);
            File settings = new File(destination, "config.json");
            if (config != null && !settings.exists()) Files.write(settings.toPath(), config);
            added++;
        }
        return "Using " + added + " mod(s) from the folder" + problems;
    }

    private static void move(File folder, File parent) throws IOException {
        File target = new File(parent, folder.getName());
        for (int i = 2; target.exists(); i++) target = new File(parent, folder.getName() + "-" + i);
        if (!folder.renameTo(target)) throw new IOException("Could not switch off " + folder.getName());
    }

    static final class Info {
        File folder;
        String name, version, author;
        boolean enabled;
        boolean code;
        String id;
        final List<String> requires = new ArrayList<>();
    }

    static List<Info> scan(File mods, boolean enabled) {
        List<Info> found = new ArrayList<>();
        File[] folders = mods.listFiles(File::isDirectory);
        if (folders == null) return found;
        for (File folder : folders) found.add(read(folder, enabled));
        return found;
    }

    private static Info read(File folder, boolean enabled) {
            Info info = new Info();
            info.folder = folder;
            info.name = folder.getName();
            info.enabled = enabled;
            File[] files = folder.listFiles((dir, name) -> name.equalsIgnoreCase("manifest.json"));
            if (files != null && files.length > 0) {
                try (InputStream in = new FileInputStream(files[0])) {
                    JSONObject json = parse(in);
                    String name = field(json, "Name");
                    if (name != null) info.name = name;
                    info.version = field(json, "Version");
                    info.author = field(json, "Author");
                    info.id = field(json, "UniqueID");
                    info.code = field(json, "EntryDll") != null;
                    requirements(json, info.requires);
                } catch (IOException | JSONException e) {
                    info.name += " (unreadable manifest)";
                }
            }
            return info;
    }

    private static void requirements(JSONObject json, List<String> out) {
        JSONObject pack = json.optJSONObject(key(json, "ContentPackFor"));
        if (pack != null) add(out, field(pack, "UniqueID"));
        JSONArray list = json.optJSONArray(key(json, "Dependencies"));
        for (int i = 0; list != null && i < list.length(); i++) {
            JSONObject item = list.optJSONObject(i);
            if (item != null && item.optBoolean(key(item, "IsRequired"), true)) add(out, field(item, "UniqueID"));
        }
    }

    private static void add(List<String> list, String value) {
        if (value != null) list.add(value);
    }

    private static String key(JSONObject json, String wanted) {
        Iterator<String> keys = json.keys();
        while (keys.hasNext()) {
            String key = keys.next();
            if (key.equalsIgnoreCase(wanted)) return key;
        }
        return wanted;
    }

    private static JSONObject parse(InputStream in) throws IOException, JSONException {
        ByteArrayOutputStream bytes = new ByteArrayOutputStream();
        copy(in, bytes);
        String text = new String(bytes.toByteArray(), StandardCharsets.UTF_8);
        if (text.startsWith("\uFEFF")) text = text.substring(1);
        return new JSONObject(clean(text));
    }

    private static String clean(String text) {
        StringBuilder out = new StringBuilder(text.length());
        int comma = -1;
        for (int i = 0; i < text.length(); i++) {
            char c = text.charAt(i);
            if (c == '"' || c == '\'') {
                int end = i + 1;
                while (end < text.length() && text.charAt(end) != c) end += text.charAt(end) == '\\' ? 2 : 1;
                end = Math.min(end, text.length() - 1);
                out.append(text, i, end + 1);
                i = end;
                comma = -1;
            } else if (text.startsWith("//", i)) {
                while (i + 1 < text.length() && text.charAt(i + 1) != '\n') i++;
            } else if (text.startsWith("/*", i)) {
                int end = text.indexOf("*/", i + 2);
                i = end < 0 ? text.length() : end + 1;
            } else {
                if ((c == '}' || c == ']') && comma >= 0) out.setCharAt(comma, ' ');
                if (c == ',') comma = out.length();
                else if (!Character.isWhitespace(c)) comma = -1;
                out.append(c);
            }
        }
        return out.toString();
    }

    private static String field(JSONObject json, String wanted) {
        Iterator<String> keys = json.keys();
        while (keys.hasNext()) {
            String key = keys.next();
            if (key.equalsIgnoreCase(wanted)) {
                String value = json.optString(key).trim();
                return value.isEmpty() ? null : value;
            }
        }
        return null;
    }

    private static void copy(InputStream in, OutputStream out) throws IOException {
        byte[] buffer = new byte[65536];
        int read;
        while ((read = in.read(buffer)) != -1) out.write(buffer, 0, read);
    }

    private static void copyTree(File from, File to) throws IOException {
        if (from.isDirectory()) {
            to.mkdirs();
            File[] children = from.listFiles();
            if (children == null) return;
            for (File child : children) copyTree(child, new File(to, child.getName()));
        } else {
            try (InputStream in = new FileInputStream(from); OutputStream out = new FileOutputStream(to)) {
                copy(in, out);
            }
        }
    }

    static List<String> keybinds(File file) throws IOException, JSONException {
        List<String> lines = new ArrayList<>();
        try (InputStream in = new FileInputStream(file)) {
            JSONArray binds = parse(in).getJSONArray("binds");
            for (int i = 0; i < binds.length(); i++) {
                JSONObject bind = binds.getJSONObject(i);
                lines.add(bind.getString("setting") + ":  " + bind.getString("keys"));
            }
        }
        return lines;
    }

    static boolean usesMicrophone(File folder) {
        File[] children = folder.listFiles();
        if (children == null) return folder.getName().equalsIgnoreCase("PortAudioSharp.dll");
        for (File child : children) {
            if (usesMicrophone(child)) return true;
        }
        return false;
    }

    static void delete(File file) {
        File[] children = file.listFiles();
        if (children != null) {
            for (File child : children) delete(child);
        }
        file.delete();
    }
}
