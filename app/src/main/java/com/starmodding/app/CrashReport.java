package com.starmodding.app;

import android.app.ApplicationExitInfo;

import java.io.BufferedReader;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.List;

final class CrashReport {
    private static final class Field {
        int number;
        long value;
        byte[] bytes;

        String text() {
            return bytes == null ? "" : new String(bytes, StandardCharsets.UTF_8);
        }
    }

    static String read(ApplicationExitInfo exit) {
        try (InputStream in = exit.getTraceInputStream()) {
            if (in == null) return "Android kept no crash details\n";
            return describe(parse(bytes(in)), false);
        } catch (IOException | RuntimeException e) {
            return "Could not read crash details: " + e + "\n";
        }
    }

    static String full(ApplicationExitInfo exit) {
        boolean tombstone = exit.getReason() == ApplicationExitInfo.REASON_CRASH_NATIVE;
        if (!tombstone && exit.getReason() != ApplicationExitInfo.REASON_ANR) return "";
        try (InputStream in = exit.getTraceInputStream()) {
            if (in == null) return "Android kept no details\n";
            byte[] data = bytes(in);
            return tombstone ? describe(parse(data), true) : new String(data, StandardCharsets.UTF_8);
        } catch (IOException | RuntimeException e) {
            return "Could not read details: " + e + "\n";
        }
    }

    private static byte[] bytes(InputStream in) throws IOException {
        ByteArrayOutputStream bytes = new ByteArrayOutputStream();
        byte[] buffer = new byte[65536];
        int read;
        while ((read = in.read(buffer)) != -1) bytes.write(buffer, 0, read);
        return bytes.toByteArray();
    }

    static String mainThread(ApplicationExitInfo exit) {
        try (InputStream in = exit.getTraceInputStream()) {
            if (in == null) return "Android kept no freeze details\n";
            BufferedReader reader = new BufferedReader(new InputStreamReader(in, StandardCharsets.UTF_8));
            StringBuilder out = new StringBuilder();
            int lines = 0;
            String line;
            while ((line = reader.readLine()) != null && lines < 60) {
                if (lines == 0 && !line.startsWith("\"main\" ")) continue;
                if (line.isEmpty()) break;
                out.append(line).append('\n');
                lines++;
            }
            return out.toString();
        } catch (IOException | RuntimeException e) {
            return "Could not read freeze details: " + e + "\n";
        }
    }

    private static String describe(List<Field> tombstone, boolean everything) {
        StringBuilder out = new StringBuilder();
        long crashed = 0;
        for (Field field : tombstone) {
            if (field.number == 6) crashed = field.value;
            if (field.number == 14) out.append("Abort: ").append(field.text()).append('\n');
        }

        List<String> logs = new ArrayList<>();
        for (Field field : tombstone) {
            if (field.number != 18) continue;
            for (Field message : parse(field.bytes)) {
                if (message.number != 2) continue;
                String tag = "";
                String text = "";
                long priority = 0;
                for (Field part : parse(message.bytes)) {
                    if (part.number == 4) priority = part.value;
                    if (part.number == 5) tag = part.text();
                    if (part.number == 6) text = part.text();
                }
                if (everything || priority >= 5 || tag.contains("mono") || tag.contains("DOTNET")) {
                    logs.add(tag + ": " + text);
                }
            }
        }
        for (String line : logs.subList(everything ? 0 : Math.max(0, logs.size() - 25), logs.size())) {
            out.append(line).append('\n');
        }

        for (Field field : tombstone) {
            if (field.number != 16) continue;
            long id = 0;
            byte[] thread = null;
            for (Field entry : parse(field.bytes)) {
                if (entry.number == 1) id = entry.value;
                if (entry.number == 2) thread = entry.bytes;
            }
            if (thread == null || !everything && id != crashed) continue;
            List<Field> parts = parse(thread);
            if (everything) {
                out.append("Thread ").append(id);
                for (Field part : parts) {
                    if (part.number == 2) out.append(' ').append(part.text());
                }
                out.append(id == crashed ? " (crashed)\n" : "\n");
            }
            int frames = 0;
            for (Field part : parts) {
                if (part.number != 4 || !everything && frames++ >= 20) continue;
                String function = "";
                String file = "";
                for (Field frame : parse(part.bytes)) {
                    if (frame.number == 4) function = frame.text();
                    if (frame.number == 6) file = frame.text();
                }
                out.append("at ").append(file.substring(file.lastIndexOf('/') + 1))
                        .append(' ').append(function).append('\n');
            }
        }
        return out.toString();
    }

    private static List<Field> parse(byte[] data) {
        List<Field> fields = new ArrayList<>();
        int[] position = {0};
        while (position[0] < data.length) {
            long key = number(data, position);
            Field field = new Field();
            field.number = (int) (key >>> 3);
            int type = (int) (key & 7);
            if (type == 0) {
                field.value = number(data, position);
            } else if (type == 2) {
                int length = (int) number(data, position);
                field.bytes = new byte[length];
                System.arraycopy(data, position[0], field.bytes, 0, length);
                position[0] += length;
            } else if (type == 1) {
                position[0] += 8;
            } else if (type == 5) {
                position[0] += 4;
            } else {
                break;
            }
            fields.add(field);
        }
        return fields;
    }

    private static long number(byte[] data, int[] position) {
        long result = 0;
        for (int shift = 0; shift < 64; shift += 7) {
            byte next = data[position[0]++];
            result |= (long) (next & 0x7F) << shift;
            if (next >= 0) break;
        }
        return result;
    }
}
