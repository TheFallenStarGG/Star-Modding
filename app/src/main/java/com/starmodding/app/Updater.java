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
import android.content.pm.PackageInfo;
import android.content.pm.PackageInstaller;
import android.content.pm.PackageManager;
import android.net.Uri;
import android.os.Build;
import android.os.Process;
import android.provider.Settings;

import org.json.JSONObject;

import java.io.ByteArrayInputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.security.Signature;
import java.security.cert.CertificateFactory;
import java.security.cert.X509Certificate;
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
    private boolean checking;
    private boolean checked;

    private final BroadcastReceiver receiver = new BroadcastReceiver() {
        @Override
        public void onReceive(Context context, Intent intent) {
            int status = intent.getIntExtra(PackageInstaller.EXTRA_STATUS, PackageInstaller.STATUS_FAILURE);
            if (status == PackageInstaller.STATUS_PENDING_USER_ACTION) {
                Intent confirm = intent.getParcelableExtra(Intent.EXTRA_INTENT);
                if (confirm != null) activity.startActivity(confirm);
            } else if (status != PackageInstaller.STATUS_SUCCESS) {
                String reason = intent.getStringExtra(PackageInstaller.EXTRA_STATUS_MESSAGE);
                apk().delete();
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
    }

    void resume() {
        if (waitingForPermission) {
            waitingForPermission = false;
            if (activity.getPackageManager().canRequestPackageInstalls()) download();
            else require("Allow Star Modding to install apps to update it.");
            return;
        }
        if (dialog == null || !dialog.isShowing()) check();
    }

    private void check() {
        if (checking || BuildConfig.REPO.isEmpty()) return;
        checking = true;
        boolean first = !checked;
        if (first) show(new AlertDialog.Builder(activity).setMessage("Checking for updates..."));
        worker.execute(() -> {
            Payload.prune(activity);
            String failure = null;
            try {
                saved.edit().putInt("latest", latestBuild()).apply();
            } catch (Exception e) {
                failure = e.getClass().getSimpleName() + ": " + e.getMessage();
            }
            boolean needed = outdated();
            if (needed) {
                try {
                    JSONObject manifest = manifest(archive(null));
                    if (!apkNeeded(manifest) && !Payload.differs(activity, manifest)) {
                        Payload.skip(activity, manifest);
                        needed = false;
                    }
                } catch (Exception ignored) {
                }
            }
            boolean update = needed;
            String problem = failure;
            ui(() -> {
                checking = false;
                checked = true;
                if (first) dismiss();
                if (update) require(null);
                else if (first && problem != null) checkFailed(problem);
            });
        });
    }

    private void checkFailed(String problem) {
        show(new AlertDialog.Builder(activity)
                .setTitle("Could not check for updates")
                .setMessage(problem)
                .setPositiveButton("Retry", (d, which) -> {
                    checked = false;
                    dialog = null;
                    check();
                })
                .setNegativeButton("Continue", null));
    }

    private static int latestBuild() throws IOException {
        HttpURLConnection connection = (HttpURLConnection) new URL(
                "https://github.com/" + BuildConfig.REPO + "/releases/latest").openConnection();
        try {
            connection.setInstanceFollowRedirects(false);
            connection.setConnectTimeout(8000);
            connection.setReadTimeout(20000);
            connection.setRequestProperty("User-Agent", "StarModding");
            int code = connection.getResponseCode();
            String location = connection.getHeaderField("Location");
            if (location == null) throw new IOException("GitHub returned " + code);
            String tag = location.substring(location.lastIndexOf('/') + 1);
            if (!tag.startsWith(TAG_PREFIX)) throw new IOException("No release was found");
            return Integer.parseInt(tag.substring(TAG_PREFIX.length()));
        } finally {
            connection.disconnect();
        }
    }

    void destroy() {
        dismiss();
        worker.shutdownNow();
        activity.unregisterReceiver(receiver);
    }

    private boolean outdated() {
        return saved.getInt("latest", 0) > Payload.build(activity);
    }

    private void require(String problem) {
        String message = "A new version of Star Modding is out. Update to keep using the app.";
        show(new AlertDialog.Builder(activity)
                .setTitle("Update required")
                .setMessage(problem == null ? message : message + "\n\n" + problem)
                .setPositiveButton("OK", (d, which) -> update())
                .setNegativeButton("Close", (d, which) -> close()));
    }

    private void update() {
        show(new AlertDialog.Builder(activity)
                .setTitle("Updating")
                .setMessage("Checking what changed...")
                .setNegativeButton("Close", (d, which) -> close()));
        AlertDialog progress = dialog;
        worker.execute(() -> {
            try {
                String[] status = {"Checking what changed..."};
                Archive archive = archive(listener(progress, status, false));
                JSONObject manifest = manifest(archive);
                if (apkNeeded(manifest)) {
                    ui(this::install);
                    return;
                }
                Payload.apply(activity, manifest, archive,
                        (done, total) -> {
                            status[0] = "Downloading file " + (done + 1) + " of " + total;
                            ui(() -> progress.setMessage(status[0]));
                        });
                ui(this::restartPrompt);
            } catch (Exception e) {
                ui(() -> require("Update failed: " + e.getMessage()));
            }
        });
    }

    private void restartPrompt() {
        show(new AlertDialog.Builder(activity)
                .setTitle("Restart required")
                .setMessage("The update is downloaded. Restart Star Modding to use it.")
                .setPositiveButton("Restart", (d, which) -> restart())
                .setNegativeButton("Close", (d, which) -> close()));
    }

    private static String downloads(int build) {
        return "https://github.com/" + BuildConfig.REPO + "/releases/download/" + TAG_PREFIX + build + "/";
    }

    private static boolean apkNeeded(JSONObject manifest) throws Exception {
        return !BuildConfig.SHELL.equals(manifest.getString("shell"));
    }

    private Archive archive(Archive.Listener listener) throws IOException {
        return new Archive(downloads(saved.getInt("latest", 0)) + "files.zip", listener);
    }

    private Archive.Listener listener(AlertDialog progress, String[] status, boolean percent) {
        return new Archive.Listener() {
            private int shown = -1;

            @Override
            public void progress(long done, long total) {
                if (!percent) return;
                int value = (int) (done * 100 / total);
                if (value == shown) return;
                shown = value;
                status[0] = value + "%";
                ui(() -> progress.setMessage(status[0]));
            }

            @Override
            public void waiting() {
                ui(() -> progress.setMessage("Bad connection. Still trying, your progress is kept."));
            }

            @Override
            public void resumed() {
                ui(() -> progress.setMessage(status[0]));
            }
        };
    }

    private File apk() {
        return new File(activity.getCacheDir(), "update-" + saved.getInt("latest", 0) + ".apk");
    }

    private JSONObject manifest(Archive archive) throws Exception {
        int build = saved.getInt("latest", 0);
        byte[] data = archive.read("files.json");
        byte[] signature = archive.read("files.sig");
        PackageInfo info = activity.getPackageManager()
                .getPackageInfo(activity.getPackageName(), PackageManager.GET_SIGNING_CERTIFICATES);
        X509Certificate certificate = (X509Certificate) CertificateFactory.getInstance("X.509").generateCertificate(
                new ByteArrayInputStream(info.signingInfo.getApkContentsSigners()[0].toByteArray()));
        Signature verifier = Signature.getInstance("SHA256withRSA");
        verifier.initVerify(certificate.getPublicKey());
        verifier.update(data);
        if (!verifier.verify(signature)) throw new IOException("The update is not signed with the right key");
        JSONObject manifest = new JSONObject(new String(data, StandardCharsets.UTF_8));
        if (manifest.getInt("build") != build) throw new IOException("The file list is for a different build");
        return manifest;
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
                File file = apk();
                File[] cached = activity.getCacheDir().listFiles();
                if (cached != null) {
                    for (File other : cached) {
                        if (other.getName().startsWith("update-") && !other.equals(file)) other.delete();
                    }
                }
                try (OutputStream out = new FileOutputStream(file, true)) {
                    Archive.transfer(downloads(saved.getInt("latest", 0)) + ASSET, 0, -1, file.length(), out,
                            listener(progress, new String[]{"Starting..."}, true));
                }

                PackageInstaller.SessionParams params =
                        new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
                params.setAppPackageName(activity.getPackageName());
                id = installer.createSession(params);
                try (PackageInstaller.Session session = installer.openSession(id)) {
                    try (InputStream in = new FileInputStream(file);
                         OutputStream out = session.openWrite(ASSET, 0, file.length())) {
                        byte[] buffer = new byte[65536];
                        int read;
                        while ((read = in.read(buffer)) != -1) out.write(buffer, 0, read);
                        session.fsync(out);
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

    private void restart() {
        stopOtherProcesses();
        activity.startActivity(Intent.makeRestartActivityTask(activity.getComponentName()));
        Process.killProcess(Process.myPid());
    }

    private void close() {
        for (ActivityManager.AppTask task : activity.getSystemService(ActivityManager.class).getAppTasks()) {
            task.finishAndRemoveTask();
        }
        stopOtherProcesses();
        Process.killProcess(Process.myPid());
    }

    private void stopOtherProcesses() {
        for (ActivityManager.RunningAppProcessInfo process
                : activity.getSystemService(ActivityManager.class).getRunningAppProcesses()) {
            if (process.uid == Process.myUid() && process.pid != Process.myPid()) Process.killProcess(process.pid);
        }
    }
}
