package com.starmodding.app;

import android.content.Context;
import android.content.pm.ApplicationInfo;
import android.system.ErrnoException;
import android.system.Os;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.IOException;
import java.io.InputStream;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.StandardCopyOption;
import java.nio.file.StandardOpenOption;
import java.util.Arrays;
import java.util.HashSet;
import java.util.Set;

final class RuntimePatcher {
    private static final String BLOB = "libassemblies.arm64-v8a.blob.so";

    static String loader = "not found";

    static File countFile(Context context) {
        return new File(context.getCodeCacheDir(), "runtime.count");
    }

    static String report(Context context) throws IOException {
        File file = countFile(context);
        String count = file.isFile()
                ? new String(Files.readAllBytes(file.toPath()), StandardCharsets.UTF_8) : "none";
        String maps = new String(Files.readAllBytes(new File("/proc/self/maps").toPath()), StandardCharsets.UTF_8);
        return "Runtime files replaced: " + count
                + "\nPatched runtime in use: " + (maps.contains("code_cache/runtime/" + BLOB) ? "yes" : "no")
                + "\nLoader: " + loader + "\n" + mapped(maps);
    }

    private static String mapped(String maps) {
        Set<String> paths = new HashSet<>();
        for (String line : maps.split("\n")) {
            int start = line.indexOf('/');
            if (start < 0) continue;
            String path = line.substring(start);
            if ((path.contains("stardew") || path.contains("starmodding"))
                    && (path.contains(".apk") || path.contains("assembl") || path.contains("mono"))) {
                paths.add(path);
            }
        }
        StringBuilder out = new StringBuilder();
        for (String path : paths) out.append("Mapped: ").append(path).append('\n');
        return out.toString();
    }

    static String build(Context context, ApplicationInfo game) throws IOException {
        File folder = new File(context.getCodeCacheDir(), "runtime");
        File target = new File(folder, BLOB);
        long newest = Math.max(new File(game.sourceDir).lastModified(),
                Math.max(new File(context.getApplicationInfo().sourceDir).lastModified(), Payload.stamp(context)));
        if (target.isFile() && target.lastModified() > newest) return folder.getPath();

        String[] names = Payload.list(context, "runtime");
        if (names == null || names.length == 0) throw new IOException("Runtime files are missing from Star Modding");
        File[] libraries = new File(game.nativeLibraryDir).listFiles();
        if (libraries == null) throw new IOException("Could not read the game's libraries");

        folder.mkdirs();
        File[] old = folder.listFiles();
        if (old != null) {
            for (File file : old) file.delete();
        }
        int skipped = 0;
        for (File library : libraries) {
            if (library.getName().equals(BLOB)) continue;
            if (library.getName().startsWith("libaot-")) {
                skipped++;
                continue;
            }
            try {
                Os.symlink(library.getPath(), new File(folder, library.getName()).getPath());
            } catch (ErrnoException e) {
                throw new IOException("Could not link " + library.getName(), e);
            }
        }

        byte[] blob = Files.readAllBytes(new File(game.nativeLibraryDir, BLOB).toPath());
        File temp = new File(folder, BLOB + ".tmp");
        Files.write(temp.toPath(), patch(context, blob, new HashSet<>(Arrays.asList(names))));
        Files.write(countFile(context).toPath(), ("\nPrecompiled files skipped: " + skipped)
                .getBytes(StandardCharsets.UTF_8), StandardOpenOption.APPEND);
        Files.move(temp.toPath(), target.toPath(), StandardCopyOption.REPLACE_EXISTING);
        return folder.getPath();
    }

    private static byte[] patch(Context context, byte[] blob, Set<String> full) throws IOException {
        ByteBuffer file = ByteBuffer.wrap(blob).order(ByteOrder.LITTLE_ENDIAN);
        int store = findStore(file);
        int count = file.getInt(store + 8);
        int descriptors = store + 20 + file.getInt(store + 16);
        int nameOffset = descriptors + count * 28;

        ByteArrayOutputStream out = new ByteArrayOutputStream();
        out.write(blob);
        int[] offsets = new int[count];
        int[] sizes = new int[count];
        for (int i = 0; i < count; i++) {
            int length = file.getInt(nameOffset);
            String name = new String(blob, nameOffset + 4, length, StandardCharsets.UTF_8);
            nameOffset += 4 + length;
            if (!name.endsWith(".dll")) name += ".dll";
            if (!full.contains(name)) continue;
            byte[] data;
            try (InputStream in = Payload.open(context, "runtime/" + name)) {
                data = readAll(in);
            }
            offsets[i] = out.size() - store;
            sizes[i] = data.length;
            out.write(data);
        }

        int replaced = 0;
        for (int size : sizes) {
            if (size > 0) replaced++;
        }
        Files.write(countFile(context).toPath(),
                (replaced + " of " + count).getBytes(StandardCharsets.UTF_8));

        byte[] result = out.toByteArray();
        ByteBuffer patched = ByteBuffer.wrap(result).order(ByteOrder.LITTLE_ENDIAN);
        for (int i = 0; i < count; i++) {
            if (sizes[i] == 0) continue;
            patched.putInt(descriptors + i * 28 + 4, offsets[i]);
            patched.putInt(descriptors + i * 28 + 8, sizes[i]);
        }
        return result;
    }

    private static int findStore(ByteBuffer elf) throws IOException {
        if (elf.getInt(0) != 0x464C457F) throw new IOException("unknown store format");
        int sections = (int) elf.getLong(0x28);
        int size = elf.getShort(0x3A) & 0xFFFF;
        int count = elf.getShort(0x3C) & 0xFFFF;
        int names = (int) elf.getLong(sections + (elf.getShort(0x3E) & 0xFFFF) * size + 0x18);
        for (int i = 0; i < count; i++) {
            int name = names + elf.getInt(sections + i * size);
            if (name + 8 <= elf.capacity()
                    && new String(elf.array(), name, 8, StandardCharsets.US_ASCII).equals("payload\0")) {
                return (int) elf.getLong(sections + i * size + 0x18);
            }
        }
        throw new IOException("no payload section in store");
    }

    private static byte[] readAll(InputStream in) throws IOException {
        ByteArrayOutputStream bytes = new ByteArrayOutputStream();
        byte[] buffer = new byte[65536];
        int read;
        while ((read = in.read(buffer)) != -1) bytes.write(buffer, 0, read);
        return bytes.toByteArray();
    }
}
