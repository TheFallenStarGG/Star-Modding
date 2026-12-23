package com.starmodding.app;

import android.content.Context;
import android.util.Log;

import java.io.File;
import java.io.IOException;
import java.io.InputStream;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.StandardCopyOption;

final class ModHost {
    private static native String run(String path);

    static File statusFile(Context context) {
        return new File(context.getCodeCacheDir(), "host.txt");
    }

    private static File extract(Context context, String name) throws IOException {
        File target = new File(context.getCodeCacheDir(), name);
        try (InputStream in = context.getAssets().open(name)) {
            Files.copy(in, target.toPath(), StandardCopyOption.REPLACE_EXISTING);
        }
        return target;
    }

    static File errorsFile(Context context) {
        return new File(context.getCodeCacheDir(), "exceptions.txt");
    }

    private static int loadMissing(Context context, String game) throws IOException {
        File shipped = new File(new File(context.getFilesDir(), "game"), game);
        File folder = new File(context.getCodeCacheDir(), "extra");
        folder.mkdirs();
        String[] names = context.getAssets().list("runtime");
        if (names == null) return 0;
        int loaded = 0;
        for (String name : names) {
            if (new File(shipped, name).isFile()) continue;
            File target = new File(folder, name);
            try (InputStream in = context.getAssets().open("runtime/" + name)) {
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
            File host = extract(context, "StarHost.dll");
            System.loadLibrary("starhost");
            String library = context.getApplicationInfo().nativeLibraryDir + "/libstarhost.so";
            Files.write(new File(context.getCodeCacheDir(), "native.txt").toPath(),
                    library.getBytes(StandardCharsets.UTF_8));
            int extra = loadMissing(context, game);
            run(harmony.getAbsolutePath());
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
