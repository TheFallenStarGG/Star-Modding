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
        return new File(context.getFilesDir(), "host.txt");
    }

    static void start(Context context) {
        String status;
        try {
            File target = new File(context.getCodeCacheDir(), "StarHost.dll");
            try (InputStream in = context.getAssets().open("StarHost.dll")) {
                Files.copy(in, target.toPath(), StandardCopyOption.REPLACE_EXISTING);
            }
            System.loadLibrary("starhost");
            status = run(target.getAbsolutePath());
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
