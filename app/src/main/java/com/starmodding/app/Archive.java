package com.starmodding.app;

import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.charset.StandardCharsets;
import java.util.HashMap;
import java.util.Map;
import java.util.zip.DataFormatException;
import java.util.zip.Inflater;

final class Archive {
    private static final int TAIL = 131072;

    private static final class Entry {
        int method;
        int packed;
        int size;
        long offset;
    }

    interface Listener {
        void progress(long done, long total);

        void waiting();

        void resumed();
    }

    private static final class Fatal extends IOException {
        Fatal(String message) {
            super(message);
        }
    }

    private final String address;
    private final Listener listener;
    private final Map<String, Entry> entries = new HashMap<>();
    private long total;

    Archive(String address, Listener listener) throws IOException {
        this.address = address;
        this.listener = listener;
        range(0, 1);
        long start = Math.max(0, total - TAIL);
        ByteBuffer tail = ByteBuffer.wrap(range(start, (int) (total - start))).order(ByteOrder.LITTLE_ENDIAN);
        int end = tail.capacity() - 22;
        while (end >= 0 && tail.getInt(end) != 0x06054b50) end--;
        if (end < 0) throw new IOException("The update archive is damaged");
        int count = tail.getShort(end + 10) & 0xFFFF;
        int length = tail.getInt(end + 12);
        long directory = tail.getInt(end + 16) & 0xFFFFFFFFL;
        ByteBuffer list = ByteBuffer.wrap(range(directory, length)).order(ByteOrder.LITTLE_ENDIAN);
        int at = 0;
        for (int i = 0; i < count; i++) {
            if (list.getInt(at) != 0x02014b50) throw new IOException("The update archive is damaged");
            Entry entry = new Entry();
            entry.method = list.getShort(at + 10) & 0xFFFF;
            entry.packed = list.getInt(at + 20);
            entry.size = list.getInt(at + 24);
            int name = list.getShort(at + 28) & 0xFFFF;
            int extra = list.getShort(at + 30) & 0xFFFF;
            int comment = list.getShort(at + 32) & 0xFFFF;
            entry.offset = list.getInt(at + 42) & 0xFFFFFFFFL;
            entries.put(new String(list.array(), at + 46, name, StandardCharsets.UTF_8), entry);
            at += 46 + name + extra + comment;
        }
    }

    byte[] read(String name) throws IOException {
        Entry entry = entries.get(name);
        if (entry == null) throw new IOException("The update archive has no " + name);
        ByteBuffer header = ByteBuffer.wrap(range(entry.offset, 30)).order(ByteOrder.LITTLE_ENDIAN);
        long data = entry.offset + 30 + (header.getShort(26) & 0xFFFF) + (header.getShort(28) & 0xFFFF);
        byte[] packed = entry.packed == 0 ? new byte[0] : range(data, entry.packed);
        if (entry.method == 0) return packed;
        Inflater inflater = new Inflater(true);
        try {
            inflater.setInput(packed);
            byte[] result = new byte[entry.size];
            int done = 0;
            while (done < result.length && !inflater.finished()) {
                int read = inflater.inflate(result, done, result.length - done);
                if (read == 0 && inflater.needsInput()) break;
                done += read;
            }
            if (done != result.length) throw new IOException(name + " is damaged");
            return result;
        } catch (DataFormatException e) {
            throw new IOException(name + " is damaged", e);
        } finally {
            inflater.end();
        }
    }

    private byte[] range(long start, int length) throws IOException {
        ByteArrayOutputStream out = new ByteArrayOutputStream(length);
        total = transfer(address, start, start + length - 1, 0, out, listener);
        return out.toByteArray();
    }

    static long transfer(String address, long from, long to, long done, OutputStream out, Listener listener)
            throws IOException {
        int failures = 0;
        boolean waiting = false;
        while (true) {
            HttpURLConnection connection = null;
            try {
                connection = (HttpURLConnection) new URL(address).openConnection();
                connection.setConnectTimeout(15000);
                connection.setReadTimeout(30000);
                connection.setRequestProperty("User-Agent", "StarModding");
                connection.setRequestProperty("Accept-Encoding", "identity");
                connection.setRequestProperty("Range", "bytes=" + (from + done) + "-" + (to < 0 ? "" : to));
                int code = connection.getResponseCode();
                String range = connection.getHeaderField("Content-Range");
                long total = range == null ? -1 : Long.parseLong(range.substring(range.lastIndexOf('/') + 1));
                if (code == 416 && to < 0 && done == total) return total;
                if (code >= 400 && code < 500 && code != 408 && code != 429) {
                    throw new Fatal("GitHub returned " + code);
                }
                if (code != 206 || total < 0) throw new IOException("GitHub returned " + code);
                long expected = to < 0 ? total - from : to - from + 1;
                try (InputStream in = connection.getInputStream()) {
                    byte[] buffer = new byte[16384];
                    int read;
                    while (done < expected && (read = in.read(buffer)) != -1) {
                        if (waiting) {
                            waiting = false;
                            listener.resumed();
                        }
                        try {
                            out.write(buffer, 0, read);
                        } catch (IOException e) {
                            throw new Fatal("Could not save the download: " + e.getMessage());
                        }
                        done += read;
                        failures = 0;
                        if (listener != null) listener.progress(done, expected);
                    }
                }
                if (done < expected) throw new IOException("The download was cut off");
                return total;
            } catch (Fatal e) {
                throw e;
            } catch (IOException e) {
                failures++;
                if (listener == null && failures >= 3) throw e;
                if (listener != null) {
                    waiting = true;
                    listener.waiting();
                }
                try {
                    Thread.sleep(Math.min(failures, 10) * 1000L);
                } catch (InterruptedException stop) {
                    throw new IOException("The download was stopped");
                }
            } finally {
                if (connection != null) connection.disconnect();
            }
        }
    }
}
