package com.starmodding.app;

import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.io.RandomAccessFile;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.charset.StandardCharsets;

final class AssemblyUnpacker {
    private static final int STORE_MAGIC = 0x41424158;
    private static final int LZ4_MAGIC = 0x5A4C4158;
    private static final int HEADER_SIZE = 20;
    private static final int DESCRIPTOR_SIZE = 28;

    static final class Result {
        int version;
        int count;
    }

    static Result unpack(InputStream source, File temp, File folder) throws IOException {
        try (InputStream in = source; OutputStream out = new FileOutputStream(temp)) {
            byte[] buffer = new byte[65536];
            int read;
            while ((read = in.read(buffer)) != -1) out.write(buffer, 0, read);
        }
        try (RandomAccessFile file = new RandomAccessFile(temp, "r")) {
            long store = findStore(file);
            ByteBuffer header = read(file, store, HEADER_SIZE);
            if (header.getInt() != STORE_MAGIC) throw new IOException("unknown store format");
            Result result = new Result();
            result.version = header.getInt();
            result.count = header.getInt();
            header.getInt();
            int indexSize = header.getInt();
            int format = result.version & 0xFFFF;
            if (format != 2 && format != 3) {
                throw new IOException("unsupported store version 0x" + Integer.toHexString(result.version));
            }
            if (result.count <= 0 || result.count > 10000 || indexSize < 0) throw new IOException("corrupt store header");

            long descriptorStart = store + HEADER_SIZE + indexSize;
            ByteBuffer descriptors = read(file, descriptorStart, result.count * DESCRIPTOR_SIZE);
            long nameOffset = descriptorStart + (long) result.count * DESCRIPTOR_SIZE;
            String limit = folder.getCanonicalPath() + File.separator;

            for (int i = 0; i < result.count; i++) {
                int length = read(file, nameOffset, 4).getInt();
                if (length <= 0 || length > 4096) throw new IOException("corrupt assembly name");
                String name = new String(read(file, nameOffset + 4, length).array(), StandardCharsets.UTF_8);
                nameOffset += 4 + length;
                if (!name.endsWith(".dll")) name += ".dll";

                int dataOffset = descriptors.getInt(i * DESCRIPTOR_SIZE + 4);
                int dataSize = descriptors.getInt(i * DESCRIPTOR_SIZE + 8);
                byte[] data = read(file, store + dataOffset, dataSize).array();

                File target = new File(folder, name);
                if (!target.getCanonicalPath().startsWith(limit)) throw new IOException("unsafe assembly name");
                target.getParentFile().mkdirs();
                try (OutputStream out = new FileOutputStream(target)) {
                    out.write(decompress(data));
                }
            }
            return result;
        } finally {
            temp.delete();
        }
    }

    private static ByteBuffer read(RandomAccessFile file, long offset, int size) throws IOException {
        if (offset < 0 || size < 0 || offset + size > file.length()) throw new IOException("store is truncated");
        byte[] bytes = new byte[size];
        file.seek(offset);
        file.readFully(bytes);
        return ByteBuffer.wrap(bytes).order(ByteOrder.LITTLE_ENDIAN);
    }

    private static long findStore(RandomAccessFile file) throws IOException {
        int magic = read(file, 0, 4).getInt();
        if (magic == STORE_MAGIC) return 0;
        if (magic != 0x464C457F) throw new IOException("unknown store format");

        ByteBuffer elf = read(file, 0, 64);
        if (elf.get(4) != 2) throw new IOException("store is not 64-bit");
        long sections = elf.getLong(0x28);
        int sectionSize = elf.getShort(0x3A) & 0xFFFF;
        int sectionCount = elf.getShort(0x3C) & 0xFFFF;
        int namesIndex = elf.getShort(0x3E) & 0xFFFF;
        long names = read(file, sections + (long) namesIndex * sectionSize, sectionSize).getLong(0x18);

        for (int i = 0; i < sectionCount; i++) {
            ByteBuffer section = read(file, sections + (long) i * sectionSize, sectionSize);
            long nameStart = names + (section.getInt(0) & 0xFFFFFFFFL);
            if (nameStart + 8 > file.length()) continue;
            if (new String(read(file, nameStart, 8).array(), StandardCharsets.US_ASCII).equals("payload\0")) {
                return section.getLong(0x18);
            }
        }
        throw new IOException("no payload section in store");
    }

    private static byte[] decompress(byte[] data) throws IOException {
        if (data.length < 12) return data;
        ByteBuffer header = ByteBuffer.wrap(data).order(ByteOrder.LITTLE_ENDIAN);
        if (header.getInt(0) != LZ4_MAGIC) return data;
        int size = header.getInt(8);
        if (size < 0 || size > 256 * 1024 * 1024) throw new IOException("corrupt compressed assembly");

        byte[] out = new byte[size];
        int in = 12;
        int pos = 0;
        try {
            while (in < data.length) {
                int token = data[in++] & 0xFF;
                int literals = token >>> 4;
                if (literals == 15) {
                    int more;
                    do {
                        more = data[in++] & 0xFF;
                        literals += more;
                    } while (more == 255);
                }
                System.arraycopy(data, in, out, pos, literals);
                in += literals;
                pos += literals;
                if (in >= data.length) break;

                int offset = (data[in] & 0xFF) | ((data[in + 1] & 0xFF) << 8);
                in += 2;
                int match = token & 0x0F;
                if (match == 15) {
                    int more;
                    do {
                        more = data[in++] & 0xFF;
                        match += more;
                    } while (more == 255);
                }
                match += 4;
                int from = pos - offset;
                if (offset == 0 || from < 0) throw new IOException("corrupt compressed assembly");
                for (int i = 0; i < match; i++) out[pos++] = out[from + i];
            }
        } catch (IndexOutOfBoundsException e) {
            throw new IOException("corrupt compressed assembly");
        }
        if (pos != size) throw new IOException("corrupt compressed assembly");
        return out;
    }
}
