package com.starmodding.app;

import android.content.pm.ApplicationInfo;
import android.content.pm.PackageInfo;
import android.content.pm.PackageManager;

import java.io.BufferedInputStream;
import java.io.DataInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.util.ArrayList;
import java.util.Enumeration;
import java.util.List;
import java.util.zip.ZipEntry;
import java.util.zip.ZipFile;

final class GameInspector {
    private static final int MAGIC = 0x58414241;

    static String inspect(PackageManager pm, String name) {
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
                            try (InputStream in = zip.getInputStream(entry)) {
                                out.append(readStore(in)).append('\n');
                            }
                        }
                    }
                }
            }
            out.append("Loose assemblies: ").append(looseAssemblies);
            return out.toString();
        } catch (PackageManager.NameNotFoundException e) {
            return "Game not found";
        } catch (IOException e) {
            return "Could not read game: " + e.getMessage();
        }
    }

    private static String readStore(InputStream raw) throws IOException {
        DataInputStream in = new DataInputStream(new BufferedInputStream(raw, 65536));
        int window = 0;
        int next;
        while ((next = in.read()) != -1) {
            window = (window >>> 8) | (next << 24);
            if (window == MAGIC) {
                int version = Integer.reverseBytes(in.readInt());
                int count = Integer.reverseBytes(in.readInt());
                return "  store version 0x" + Integer.toHexString(version) + ", " + count + " assemblies";
            }
        }
        return "  unknown store format";
    }
}
