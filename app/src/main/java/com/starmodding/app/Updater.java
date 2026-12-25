package com.starmodding.app;

import android.app.Activity;
import android.app.ActivityManager;
import android.app.AlertDialog;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.content.SharedPreferences;
import android.content.pm.PackageInstaller;
import android.net.Uri;
import android.os.Build;
import android.os.Process;
import android.provider.Settings;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

final class Updater {
    private static final String STATUS = "com.starmodding.app.INSTALL_STATUS";
    private static final String TAG_PREFIX = "build-";
    private static final String ASSET = "StarModding.apk";

    private final Activity activity;
    private final ExecutorService worker = Executors.newSingleThreadExecutor();
    private final SharedPreferences saved;
    private AlertDialog dialog;
    private boolean waitingForPermission;

    private final BroadcastReceiver receiver = new BroadcastReceiver() {
        @Override
        public void onReceive(Context context, Intent intent) {
            int status = intent.getIntExtra(PackageInstaller.EXTRA_STATUS, PackageInstaller.STATUS_FAILURE);
            if (status == PackageInstaller.STATUS_PENDING_USER_ACTION) {
                Intent confirm = intent.getParcelableExtra(Intent.EXTRA_INTENT);
                if (confirm != null) activity.startActivity(confirm);
            } else if (status != PackageInstaller.STATUS_SUCCESS) {
                String reason = intent.getStringExtra(PackageInstaller.EXTRA_STATUS_MESSAGE);
                require("The update was not installed" + (reason == null ? "." : ": " + reason));
            }
        }
    };

    Updater(Activity activity) {
        this.activity = activity;
        saved = activity.getSharedPreferences("updates", Context.MODE_PRIVATE);
    }

    void start() {
        activity.registerReceiver(receiver, new IntentFilter(STATUS));
        if (BuildConfig.REPO.isEmpty()) return;
        show(new AlertDialog.Builder(activity).setMessage("Checking for updates..."));
        worker.execute(() -> {
            try {
                JSONObject release = latest();
                String tag = release.getString("tag_name");
                if (tag.startsWith(TAG_PREFIX)) {
                    saved.edit().putInt("latest", Integer.parseInt(tag.substring(TAG_PREFIX.length()))).apply();
                }
            } catch (Exception ignored) {
            }
            ui(() -> {
                dismiss();
                if (outdated()) require(null);
            });
        });
    }

    void resume() {
        if (!waitingForPermission) return;
        waitingForPermission = false;
        if (activity.getPackageManager().canRequestPackageInstalls()) download();
        else require("Allow Star Modding to install apps to update it.");
    }

    void destroy() {
        dismiss();
        worker.shutdownNow();
        activity.unregisterReceiver(receiver);
    }

    private boolean outdated() {
        return saved.getInt("latest", 0) > BuildConfig.VERSION_CODE;
    }

    private void require(String problem) {
        String message = "A new version of Star Modding is out. Update to keep using the app.";
        show(new AlertDialog.Builder(activity)
                .setTitle("Update required")
                .setMessage(problem == null ? message : message + "\n\n" + problem)
                .setPositiveButton("OK", (d, which) -> install())
                .setNegativeButton("Close", (d, which) -> close()));
    }

    private void install() {
        if (activity.getPackageManager().canRequestPackageInstalls()) {
            download();
            return;
        }
        waitingForPermission = true;
        activity.startActivity(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,
                Uri.parse("package:" + activity.getPackageName())));
    }

    private void download() {
        show(new AlertDialog.Builder(activity)
                .setTitle("Downloading update")
                .setMessage("Starting...")
                .setNegativeButton("Close", (d, which) -> close()));
        AlertDialog progress = dialog;
        worker.execute(() -> {
            PackageInstaller installer = activity.getPackageManager().getPackageInstaller();
            int id = -1;
            try {
                JSONArray assets = latest().getJSONArray("assets");
                String address = null;
                for (int i = 0; i < assets.length(); i++) {
                    JSONObject asset = assets.getJSONObject(i);
                    if (ASSET.equals(asset.getString("name"))) address = asset.getString("browser_download_url");
                }
                if (address == null) throw new IOException("The release has no " + ASSET);

                PackageInstaller.SessionParams params =
                        new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
                params.setAppPackageName(activity.getPackageName());
                id = installer.createSession(params);
                try (PackageInstaller.Session session = installer.openSession(id)) {
                    HttpURLConnection connection = open(address);
                    long length = connection.getContentLengthLong();
                    try (InputStream in = connection.getInputStream();
                         OutputStream out = session.openWrite(ASSET, 0, length)) {
                        byte[] buffer = new byte[65536];
                        long done = 0;
                        int shown = -1;
                        int read;
                        while ((read = in.read(buffer)) != -1) {
                            out.write(buffer, 0, read);
                            done += read;
                            int percent = length > 0 ? (int) (done * 100 / length) : 0;
                            if (percent != shown) {
                                shown = percent;
                                String text = percent + "%";
                                ui(() -> progress.setMessage(text));
                            }
                        }
                        if (length > 0 && done != length) throw new IOException("The download was cut off");
                        session.fsync(out);
                    } finally {
                        connection.disconnect();
                    }
                    int flags = PendingIntent.FLAG_UPDATE_CURRENT;
                    if (Build.VERSION.SDK_INT >= 31) flags |= PendingIntent.FLAG_MUTABLE;
                    PendingIntent result = PendingIntent.getBroadcast(activity, id,
                            new Intent(STATUS).setPackage(activity.getPackageName()), flags);
                    session.commit(result.getIntentSender());
                }
                ui(() -> require("Tap OK if the install prompt did not appear."));
            } catch (Exception e) {
                if (id != -1) {
                    try {
                        installer.abandonSession(id);
                    } catch (RuntimeException ignored) {
                    }
                }
                ui(() -> require("Download failed: " + e.getMessage()));
            }
        });
    }

    private static HttpURLConnection open(String address) throws IOException {
        HttpURLConnection connection = (HttpURLConnection) new URL(address).openConnection();
        connection.setConnectTimeout(8000);
        connection.setReadTimeout(20000);
        connection.setRequestProperty("User-Agent", "StarModding");
        if (connection.getResponseCode() != 200) {
            int code = connection.getResponseCode();
            connection.disconnect();
            throw new IOException("GitHub returned " + code);
        }
        return connection;
    }

    private static JSONObject latest() throws Exception {
        HttpURLConnection connection = open("https://api.github.com/repos/" + BuildConfig.REPO + "/releases/latest");
        try (InputStream in = connection.getInputStream()) {
            ByteArrayOutputStream out = new ByteArrayOutputStream();
            byte[] buffer = new byte[8192];
            int read;
            while ((read = in.read(buffer)) != -1) out.write(buffer, 0, read);
            return new JSONObject(new String(out.toByteArray(), StandardCharsets.UTF_8));
        } finally {
            connection.disconnect();
        }
    }

    private void ui(Runnable action) {
        activity.runOnUiThread(() -> {
            if (!activity.isDestroyed() && !activity.isFinishing()) action.run();
        });
    }

    private void show(AlertDialog.Builder builder) {
        dismiss();
        dialog = builder.setCancelable(false).show();
    }

    private void dismiss() {
        if (dialog != null) dialog.dismiss();
        dialog = null;
    }

    private void close() {
        for (ActivityManager.AppTask task : activity.getSystemService(ActivityManager.class).getAppTasks()) {
            task.finishAndRemoveTask();
        }
        Process.killProcess(Process.myPid());
    }
}
