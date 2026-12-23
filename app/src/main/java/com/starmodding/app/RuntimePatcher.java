package com.starmodding.app;

import android.content.Context;
import android.content.pm.ApplicationInfo;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileOutputStream;
import java.io.FilterOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.StandardCopyOption;
import java.util.Arrays;
import java.util.Enumeration;
import java.util.HashSet;
import java.util.Set;
import java.util.zip.CRC32;
import java.util.zip.ZipEntry;
import java.util.zip.ZipFile;
import java.util.zip.ZipOutputStream;

final class RuntimePatcher {
    private static final int ALIGNMENT = 16384;

    private static final class Counter extends FilterOutputStream {
        long count;

        Counter(OutputStream out) {
            super(out);
        }

        @Override
        public void write(int b) throws IOException {
            out.write(b);
            count++;
        }

        @Override
        public void write(byte[] b, int offset, int length) throws IOException {
            out.write(b, offset, length);
            count += length;
        }
    }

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
                + "\nPatched runtime in use: " + (maps.contains("runtime.apk") ? "yes" : "no")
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
        File target = new File(context.getCodeCacheDir(), "runtime.apk");
        long newest = Math.max(new File(game.sourceDir).lastModified(),
                new File(context.getApplicationInfo().sourceDir).lastModified());
        if (target.isFile() && target.lastModified() > newest) return target.getPath();

        String[] names = context.getAssets().list("runtime");
        if (names == null || names.length == 0) throw new IOException("Runtime files are missing from Star Modding");
        Set<String> full = new HashSet<>(Arrays.asList(names));

        File temp = new File(context.getCodeCacheDir(), "runtime.tmp");
        String[] apks = new String[game.splitSourceDirs == null ? 1 : game.splitSourceDirs.length + 1];
        apks[0] = game.sourceDir;
        if (game.splitSourceDirs != null) System.arraycopy(game.splitSourceDirs, 0, apks, 1, apks.length - 1);

        Set<String> added = new HashSet<>();
        try (Counter counter = new Counter(new FileOutputStream(temp));
             ZipOutputStream out = new ZipOutputStream(counter)) {
            for (String apk : apks) {
                try (ZipFile zip = new ZipFile(apk)) {
                    Enumeration<? extends ZipEntry> entries = zip.entries();
                    while (entries.hasMoreElements()) {
                        ZipEntry entry = entries.nextElement();
                        String name = entry.getName();
                        if (!name.startsWith("lib/arm64-v8a/") || !added.add(name)) continue;
                        byte[] data;
                        try (InputStream in = zip.getInputStream(entry)) {
                            data = readAll(in);
                        }
                        if (name.endsWith("/libassemblies.arm64-v8a.blob.so")) data = patch(context, data, full);
                        add(out, counter, name, data);
                    }
                }
            }
        }
        Files.move(temp.toPath(), target.toPath(), StandardCopyOption.REPLACE_EXISTING);
        return target.getPath();
    }

    private static void add(ZipOutputStream out, Counter counter, String name, byte[] data) throws IOException {
        ZipEntry entry = new ZipEntry(name);
        CRC32 crc = new CRC32();
        crc.update(data);
        entry.setMethod(ZipEntry.STORED);
        entry.setSize(data.length);
        entry.setCompressedSize(data.length);
        entry.setCrc(crc.getValue());
        entry.setTime(315532800000L + 86400000L);
        out.flush();
        long start = counter.count + 30 + name.getBytes(StandardCharsets.UTF_8).length + 4;
        int padding = (int) ((ALIGNMENT - start % ALIGNMENT) % ALIGNMENT);
        byte[] extra = new byte[4 + padding];
        ByteBuffer.wrap(extra).order(ByteOrder.LITTLE_ENDIAN).putShort((short) 0xD935).putShort((short) padding);
        entry.setExtra(extra);
        out.putNextEntry(entry);
        out.write(data);
        out.closeEntry();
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
            try (InputStream in = context.getAssets().open("runtime/" + name)) {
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
