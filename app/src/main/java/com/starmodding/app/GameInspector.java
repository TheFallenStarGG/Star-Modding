package com.starmodding.app;

import android.content.pm.ApplicationInfo;
import android.content.pm.PackageInfo;
import android.content.pm.PackageManager;

import java.io.File;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.ArrayList;
import java.util.Enumeration;
import java.util.List;
import java.util.zip.ZipEntry;
import java.util.zip.ZipFile;

final class GameInspector {
    static synchronized String inspect(PackageManager pm, String name, File files, File cache) {
        try {
            PackageInfo info = pm.getPackageInfo(name, 0);
            ApplicationInfo app = info.applicationInfo;
            List<String> apks = new ArrayList<>();
            apks.add(app.sourceDir);
            if (app.splitSourceDirs != null) {
                for (String split : app.splitSourceDirs) apks.add(split);
            }

            StringBuilder out = new StringBuilder();
            out.append(name).append(' ').append(info.versionName).append('\n');
            out.append("APK files: ").append(apks.size()).append('\n');

            int looseAssemblies = 0;
            for (String path : apks) {
                try (ZipFile zip = new ZipFile(path)) {
                    Enumeration<? extends ZipEntry> entries = zip.entries();
                    while (entries.hasMoreElements()) {
                        ZipEntry entry = entries.nextElement();
                        String file = entry.getName();
                        String base = file.substring(file.lastIndexOf('/') + 1);
                        if (base.startsWith("lib_") && base.endsWith(".dll.so")) looseAssemblies++;
                        if (base.equals("libmonosgen-2.0.so") || base.equals("libmonodroid.so")) {
                            out.append(file).append('\n');
                        }
                        boolean store = base.equals("libassembly-store.so")
                                || (base.contains("assemblies") && (base.endsWith(".blob") || base.endsWith(".blob.so")));
                        if (store) {
                            out.append(file).append('\n');
                            String stamp = info.versionName + ":" + info.lastUpdateTime;
                            File folder = new File(new File(files, "game"), name);
                            File temp = new File(cache, "store.tmp");
                            out.append(unpack(zip, entry, temp, folder, stamp)).append('\n');
                            out.append("  .NET runtime: ").append(runtimeVersion(folder)).append('\n');
                        }
                    }
                }
            }
            out.append("Loose assemblies: ").append(looseAssemblies);
            return out.toString();
        } catch (PackageManager.NameNotFoundException e) {
            return "Game not found";
        } catch (IOException | RuntimeException e) {
            return "Could not read game: " + e.getMessage();
        }
    }

    private static String runtimeVersion(File folder) throws IOException {
        File library = new File(folder, "System.Private.CoreLib.dll");
        if (!library.isFile()) return "unknown";
        String text = new String(Files.readAllBytes(library.toPath()), StandardCharsets.UTF_16LE);
        String key = "ProductVersion";
        int start = text.indexOf(key);
        if (start < 0) return "unknown";
        start += key.length();
        while (start < text.length() && text.charAt(start) == 0) start++;
        int end = text.indexOf(0, start);
        return end < 0 ? "unknown" : text.substring(start, end);
    }

    private static String unpack(ZipFile zip, ZipEntry entry, File temp, File folder, String stamp) throws IOException {
        File marker = new File(folder, ".unpacked");
        if (marker.isFile()) {
            String[] saved = new String(Files.readAllBytes(marker.toPath()), StandardCharsets.UTF_8).split("\n", 2);
            if (saved.length == 2 && saved[0].equals(stamp)) return saved[1];
        }
        delete(folder);
        if (!folder.mkdirs()) throw new IOException("Could not create " + folder);
        AssemblyUnpacker.Result result = AssemblyUnpacker.unpack(zip.getInputStream(entry), temp, folder);
        String summary = "  store version 0x" + Integer.toHexString(result.version)
                + "\n  unpacked " + result.count + " assemblies"
                + "\n  StardewValley.dll: " + (new File(folder, "StardewValley.dll").isFile() ? "found" : "missing");
        Files.write(marker.toPath(), (stamp + "\n" + summary).getBytes(StandardCharsets.UTF_8));
        return summary;
    }

    private static void delete(File file) {
        File[] children = file.listFiles();
        if (children != null) {
            for (File child : children) delete(child);
        }
        file.delete();
    }
}
