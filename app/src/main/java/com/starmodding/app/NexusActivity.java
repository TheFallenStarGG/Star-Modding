package com.starmodding.app;

import android.app.Activity;
import android.content.Intent;
import android.graphics.Color;
import android.net.Uri;
import android.os.Bundle;
import android.text.InputType;
import android.view.View;
import android.view.WindowManager;
import android.widget.Button;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FilterInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

public class NexusActivity extends Activity {
    private static final String API = "https://api.nexusmods.com/v1/";
    private static final String GAME = "stardewvalley";
    private static final ExecutorService WORKER = Executors.newSingleThreadExecutor();
    private static volatile String latest = "";
    private static volatile NexusActivity visible;

    private EditText key;
    private TextView status;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);

        LinearLayout column = new LinearLayout(this);
        column.setOrientation(LinearLayout.VERTICAL);
        int side = (int) (16 * getResources().getDisplayMetrics().density);
        column.setPadding(side, side, side, side);

        column.addView(text("Nexus Mods (testing)", 24));
        column.addView(text("Paste your personal API key. It stays on this phone.", 14));

        key = new EditText(this);
        key.setHint(keyFile().isFile() ? "A key is saved. Paste to replace it" : "Personal API key");
        key.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_PASSWORD);
        key.setTextColor(Color.WHITE);
        key.setHintTextColor(Color.LTGRAY);
        column.addView(key);

        column.addView(button("Save and check key", v -> save()));
        column.addView(button("Remove key", v -> {
            keyFile().delete();
            key.setText("");
            key.setHint("Personal API key");
            report("Key removed");
        }));
        column.addView(button("Get my key", v -> open("https://www.nexusmods.com/users/myaccount?tab=api+access")));
        column.addView(button("Browse Stardew mods", v -> open("https://www.nexusmods.com/games/" + GAME + "/mods")));
        column.addView(text("On a mod's Files tab, tap Mod Manager Download and choose Star Modding.", 14));

        status = text(latest, 16);
        column.addView(status);

        ScrollView scroll = new ScrollView(this);
        scroll.setBackgroundColor(0xFF121731);
        scroll.setFitsSystemWindows(true);
        scroll.addView(column);
        setContentView(scroll);

        boolean replayed = (getIntent().getFlags() & Intent.FLAG_ACTIVITY_LAUNCHED_FROM_HISTORY) != 0;
        if (state == null && !replayed) handle(getIntent());
    }

    @Override
    protected void onNewIntent(Intent intent) {
        super.onNewIntent(intent);
        setIntent(intent);
        handle(intent);
    }

    @Override
    protected void onStart() {
        super.onStart();
        visible = this;
        status.setText(latest);
    }

    @Override
    protected void onStop() {
        super.onStop();
        if (visible == this) visible = null;
    }

    private TextView text(String value, int size) {
        TextView view = new TextView(this);
        view.setText(value);
        view.setTextSize(size);
        view.setTextColor(Color.WHITE);
        view.setPadding(0, 16, 0, 16);
        return view;
    }

    private Button button(String label, View.OnClickListener click) {
        Button button = new Button(this);
        button.setText(label);
        button.setAllCaps(false);
        button.setOnClickListener(click);
        return button;
    }

    private void open(String address) {
        try {
            startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(address)));
        } catch (RuntimeException e) {
            report("No browser could open the page");
        }
    }

    private static void report(String message) {
        latest = message;
        NexusActivity screen = visible;
        if (screen != null) screen.runOnUiThread(() -> screen.status.setText(latest));
    }

    private File keyFile() {
        return new File(getNoBackupFilesDir(), "nexus-key");
    }

    private void save() {
        String value = key.getText().toString().trim();
        if (value.isEmpty()) {
            report("Paste a key first");
            return;
        }
        File file = keyFile();
        key.setText("");
        report("Checking the key...");
        WORKER.execute(() -> {
            try {
                JSONObject user = new JSONObject(request(API + "users/validate.json", value));
                Files.write(file.toPath(), value.getBytes(StandardCharsets.UTF_8));
                report("Signed in as " + user.optString("name"));
            } catch (Exception e) {
                report("Key not saved: " + e.getMessage());
            }
        });
    }

    private void handle(Intent intent) {
        Uri link = intent.getData();
        if (link == null || !"nxm".equalsIgnoreCase(link.getScheme())) return;
        File saved = keyFile();
        File cache = getCacheDir();
        File mods = new File(getExternalFilesDir(null), "Mods");
        File disabled = new File(getExternalFilesDir(null), "DisabledMods");
        report("Download queued");
        WORKER.execute(() -> {
            try {
                if (!GAME.equalsIgnoreCase(link.getHost())) throw new IOException("That mod is not for Stardew Valley");
                String path = String.valueOf(link.getPath());
                if (!path.matches("/mods/\\d+/files/\\d+")) throw new IOException("Only single mod downloads work");
                String secret = link.getQueryParameter("key");
                String expires = link.getQueryParameter("expires");
                if (secret == null || expires == null) throw new IOException("The link is incomplete");
                if (!saved.isFile()) throw new IOException("Save your API key, then tap Mod Manager Download again");
                String api = new String(Files.readAllBytes(saved.toPath()), StandardCharsets.UTF_8);

                report("Getting the download...");
                String address = API + "games/" + GAME + path + "/download_link.json?key="
                        + Uri.encode(secret) + "&expires=" + Uri.encode(expires);
                JSONArray mirrors = new JSONArray(request(address, api));
                download(mirrors.getJSONObject(0).getString("URI").replace(" ", "%20"), cache, mods, disabled);
            } catch (Exception e) {
                report("Failed: " + e.getMessage());
            }
        });
    }

    private static HttpURLConnection connect(String address) throws IOException {
        HttpURLConnection connection = (HttpURLConnection) new URL(address).openConnection();
        connection.setConnectTimeout(15000);
        connection.setReadTimeout(30000);
        connection.setRequestProperty("User-Agent", "StarModding/" + BuildConfig.VERSION_NAME);
        return connection;
    }

    private static String request(String address, String api) throws IOException {
        HttpURLConnection connection = connect(address);
        try {
            connection.setInstanceFollowRedirects(false);
            connection.setRequestProperty("apikey", api);
            connection.setRequestProperty("Application-Name", "StarModding");
            connection.setRequestProperty("Application-Version", BuildConfig.VERSION_NAME);
            int code = connection.getResponseCode();
            InputStream stream = code < 400 ? connection.getInputStream() : connection.getErrorStream();
            String body = "";
            if (stream != null) {
                try (InputStream in = stream) {
                    ByteArrayOutputStream bytes = new ByteArrayOutputStream();
                    byte[] buffer = new byte[8192];
                    int read;
                    while ((read = in.read(buffer)) != -1) bytes.write(buffer, 0, read);
                    body = new String(bytes.toByteArray(), StandardCharsets.UTF_8);
                }
            }
            if (code != 200) {
                String reason = body;
                try {
                    reason = new JSONObject(body).optString("message", body);
                } catch (org.json.JSONException ignored) {
                }
                throw new IOException("Nexus returned " + code + " " + reason);
            }
            return body;
        } finally {
            connection.disconnect();
        }
    }

    private static void download(String address, File cache, File mods, File disabled) throws Exception {
        HttpURLConnection connection = connect(address);
        try {
            int code = connection.getResponseCode();
            if (code != 200) throw new IOException("The download server returned " + code);
            long total = connection.getContentLengthLong();
            InputStream counted = new FilterInputStream(connection.getInputStream()) {
                private long done;
                private long shown = -1;

                @Override
                public int read(byte[] buffer, int offset, int length) throws IOException {
                    int read = super.read(buffer, offset, length);
                    if (read > 0) {
                        done += read;
                        long step = done / 262144;
                        if (step != shown) {
                            shown = step;
                            report("Downloading " + size(done) + (total > 0 ? " of " + size(total) : ""));
                        }
                    } else if (read < 0 && total > 0 && done < total) {
                        throw new IOException("The download was cut off");
                    }
                    return read;
                }
            };
            int count;
            try {
                count = ModInstaller.install(counted, cache, mods);
            } catch (java.util.zip.ZipException e) {
                throw new IOException("This file is not a zip. 7z and rar files are not supported yet");
            }
            File[] added = mods.listFiles();
            if (added != null) {
                for (File folder : added) ModInstaller.delete(new File(disabled, folder.getName()));
            }
            report("Installed " + count + " mod(s)");
        } finally {
            connection.disconnect();
        }
    }

    private static String size(long bytes) {
        return String.format(java.util.Locale.US, "%.1f MB", bytes / 1048576.0);
    }
}
