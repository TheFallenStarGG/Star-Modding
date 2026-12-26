package com.starmodding.app;

import android.content.Context;
import android.util.Log;

import java.io.File;
import java.io.IOException;
import java.io.InputStream;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.StandardCopyOption;
import java.util.Arrays;

final class ModHost {
    private static native String run(String path);

    static File statusFile(Context context) {
        return new File(context.getCodeCacheDir(), "host.txt");
    }

    private static File extract(Context context, String name) throws IOException {
        File target = new File(context.getCodeCacheDir(), name);
        try (InputStream in = Payload.open(context, name)) {
            Files.copy(in, target.toPath(), StandardCopyOption.REPLACE_EXISTING);
        }
        return target;
    }

    private static void useAndroidLibc(File assembly, String library) throws IOException {
        byte[] data = Files.readAllBytes(assembly.toPath());
        byte[] placeholder = new byte[256];
        Arrays.fill(placeholder, (byte) '_');
        byte[] start = "starlibc".getBytes(StandardCharsets.UTF_8);
        System.arraycopy(start, 0, placeholder, 0, start.length);
        byte[] path = library.getBytes(StandardCharsets.UTF_8);
        if (path.length > placeholder.length) throw new IOException("Library path is too long: " + library);
        boolean found = false;
        for (int i = 0; i + placeholder.length <= data.length; i++) {
            if (matches(data, i, placeholder)) {
                Arrays.fill(data, i, i + placeholder.length, (byte) 0);
                System.arraycopy(path, 0, data, i, path.length);
                found = true;
                break;
            }
        }
        if (!found) throw new IOException("Harmony was not prepared for Android");
        Files.write(assembly.toPath(), data);
    }

    private static boolean matches(byte[] data, int offset, byte[] expected) {
        for (int i = 0; i < expected.length; i++) {
            if (data[offset + i] != expected[i]) return false;
        }
        return true;
    }

    static File modsFile(Context context) {
        return new File(context.getCodeCacheDir(), "mods.txt");
    }

    static File errorsFile(Context context) {
        return new File(context.getCodeCacheDir(), "exceptions.txt");
    }

    private static int loadMissing(Context context, String game, String source) throws IOException {
        File shipped = new File(new File(context.getFilesDir(), "game"), game);
        File folder = new File(context.getCodeCacheDir(), "extra");
        folder.mkdirs();
        String[] names = Payload.list(context, source);
        if (names == null) return 0;
        int loaded = 0;
        for (String name : names) {
            if (new File(shipped, name).isFile()) continue;
            File target = new File(folder, name);
            try (InputStream in = Payload.open(context, source + "/" + name)) {
                Files.copy(in, target.toPath(), StandardCopyOption.REPLACE_EXISTING);
            }
            run(target.getAbsolutePath());
            loaded++;
        }
        return loaded;
    }

    static void start(Context context, String game) {
        String status;
        try {
            File harmony = extract(context, "0Harmony.dll");
            File toolkit = extract(context, "SMAPI.Toolkit.CoreInterfaces.dll");
            File smapiToolkit = extract(context, "SMAPI.Toolkit.dll");
            File api = extract(context, "StardewModdingAPI.dll");
            Files.write(new File(context.getCodeCacheDir(), "mods-path.txt").toPath(),
                    new File(context.getExternalFilesDir(null), "Mods").getPath().getBytes(StandardCharsets.UTF_8));
            Files.write(new File(context.getCodeCacheDir(), "game-path.txt").toPath(),
                    new File(new File(context.getFilesDir(), "game"), game).getPath().getBytes(StandardCharsets.UTF_8));
            Files.write(new File(context.getCodeCacheDir(), "native-path.txt").toPath(),
                    context.getApplicationInfo().nativeLibraryDir.getBytes(StandardCharsets.UTF_8));
            File host = extract(context, "StarHost.dll");
            System.loadLibrary("starhost");
            String library = context.getApplicationInfo().nativeLibraryDir + "/libstarhost.so";
            useAndroidLibc(harmony, library);
            int extra = loadMissing(context, game, "runtime");
            extra += loadMissing(context, game, "libs");
            run(harmony.getAbsolutePath());
            run(toolkit.getAbsolutePath());
            run(smapiToolkit.getAbsolutePath());
            run(api.getAbsolutePath());
            status = "Extra .NET files loaded: " + extra + "\n" + run(host.getAbsolutePath())
                    + "\n" + RuntimePatcher.report(context);
        } catch (IOException | RuntimeException | UnsatisfiedLinkError e) {
            status = "Could not start mod host: " + e;
        }
        try {
            Files.write(statusFile(context).toPath(), status.getBytes(StandardCharsets.UTF_8));
        } catch (IOException e) {
            Log.e("StarModding", "Could not save mod host status", e);
        }
    }
}
