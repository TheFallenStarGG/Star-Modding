package com.starmodding.app;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.ClipboardManager;
import android.content.ContentValues;
import android.os.Environment;
import android.provider.MediaStore;
import android.content.res.ColorStateList;
import android.graphics.Color;
import android.graphics.drawable.ColorDrawable;
import android.graphics.drawable.GradientDrawable;
import android.graphics.drawable.RippleDrawable;
import android.view.Gravity;
import android.widget.Switch;
import android.widget.Toast;
import android.app.ActivityManager;
import android.app.ApplicationExitInfo;
import android.content.ClipData;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.content.pm.ResolveInfo;
import android.net.Uri;
import android.os.Bundle;
import android.provider.Settings;
import android.view.View;
import android.widget.AdapterView;
import android.widget.ArrayAdapter;
import android.widget.Button;
import android.widget.EditText;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.Spinner;
import android.widget.TextView;

import java.io.File;
import java.io.IOException;
import java.io.OutputStream;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.StandardOpenOption;
import java.util.ArrayList;
import java.util.List;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

public class MainActivity extends Activity {
    private static final int PICK_MODS = 1;
    private static final String STARDEW = "com.chucklefish.stardewvalley";

    private final ExecutorService worker = Executors.newSingleThreadExecutor();
    private final List<String> packages = new ArrayList<>();
    private TextView gameText;
    private static final int MUTED = 0xFFAAB0C4;
    private static final int CARD_BUTTON = 0xFF353A4F;

    private LinearLayout modList;
    private Button play;
    private TextView resultText;
    private TextView crashText;
    private String game;
    private Updater updater;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);

        getWindow().setBackgroundDrawable(new ColorDrawable(0xFF14161F));
        LinearLayout column = vertical();
        column.setPadding(dp(16), dp(16), dp(16), dp(24));
        column.addView(text("\u2605 Star Modding", 26, 0xFFFFD166));

        LinearLayout gameCard = card(column, "Game");
        Spinner spinner = new Spinner(this);
        gameCard.addView(spinner);
        gameText = text("", 12, MUTED);
        gameText.setTextIsSelectable(true);
        gameText.setVisibility(View.GONE);
        gameCard.addView(button("Game details", CARD_BUTTON, v -> toggle(gameText)));
        gameCard.addView(gameText);

        play = button("\u25B6  Play", 0xFF2E7D4F, v -> play());
        play.setTextSize(20);
        play.setEnabled(false);
        play.setAlpha(0.4f);
        column.addView(play);

        LinearLayout modsCard = card(column, "Mods");
        modsCard.addView(button("+  Add mods (.zip)", 0xFF3D5AFE, v -> pickMods()));
        resultText = text("", 13, MUTED);
        modsCard.addView(resultText);
        modList = vertical();
        modsCard.addView(modList);

        LinearLayout logCard = card(column, "Last session");
        crashText = text("", 12, MUTED);
        crashText.setTextIsSelectable(true);
        crashText.setVisibility(View.GONE);
        logCard.addView(button("Show / hide log", CARD_BUTTON, v -> toggle(crashText)));
        logCard.addView(button("Copy log", CARD_BUTTON, v -> {
            getSystemService(ClipboardManager.class)
                    .setPrimaryClip(ClipData.newPlainText("Star Modding log", crashText.getText()));
            Toast.makeText(this, "Log copied", Toast.LENGTH_SHORT).show();
        }));
        logCard.addView(crashText);

        LinearLayout tools = card(column, "Tools");
        File verbose = new File(getCodeCacheDir(), "verbose.txt");
        Switch detailed = new Switch(this);
        detailed.setText("Detailed logging (applies next launch)");
        detailed.setTextColor(Color.WHITE);
        detailed.setChecked(verbose.isFile());
        detailed.setOnCheckedChangeListener((view, checked) -> {
            try {
                if (checked) verbose.createNewFile();
                else verbose.delete();
            } catch (IOException e) {
                Toast.makeText(this, e.getMessage(), Toast.LENGTH_SHORT).show();
            }
        });
        tools.addView(detailed);
        tools.addView(button("Export game DLLs", CARD_BUTTON, v -> exportGameFiles()));
        EditText command = new EditText(this);
        command.setHint("Console command, e.g. help");
        command.setSingleLine(true);
        command.setTextColor(Color.WHITE);
        command.setHintTextColor(MUTED);
        tools.addView(command);
        tools.addView(button("Send command", CARD_BUTTON, v -> {
            String line = command.getText().toString().trim();
            if (line.isEmpty()) return;
            try {
                Files.write(new File(getCodeCacheDir(), "commands.txt").toPath(),
                        (line + "\n").getBytes(StandardCharsets.UTF_8),
                        StandardOpenOption.CREATE, StandardOpenOption.APPEND);
                command.setText("");
                Toast.makeText(this, "Runs once a save is loaded", Toast.LENGTH_SHORT).show();
            } catch (IOException e) {
                Toast.makeText(this, e.getMessage(), Toast.LENGTH_SHORT).show();
            }
        }));

        ScrollView scroll = new ScrollView(this);
        scroll.addView(column);
        FrameLayout root = new FrameLayout(this);
        root.setFitsSystemWindows(true);
        root.addView(scroll);
        setContentView(root);

        fillSpinner(spinner);
        showMods();

        updater = new Updater(this);
        updater.start();

        askForBackupAccess();
    }

    private void askForBackupAccess() {
        if (Backup.allowed()) return;
        new AlertDialog.Builder(this)
                .setTitle("Keep your farms and mods safe")
                .setMessage("Allow file access so Star Modding can back up to Download/StarModding. "
                        + "Without it, uninstalling the app deletes your farms and mods.")
                .setNegativeButton("Not now", null)
                .setPositiveButton("Allow", (dialog, which) -> startActivity(new Intent(
                        Settings.ACTION_MANAGE_APP_ALL_FILES_ACCESS_PERMISSION,
                        Uri.parse("package:" + getPackageName()))))
                .show();
    }

    private void backUp() {
        String error = Backup.run(getApplicationContext());
        if (error == null) return;
        runOnUiThread(() -> Toast.makeText(this, "Backup failed: " + error, Toast.LENGTH_LONG).show());
    }

    private int dp(int value) {
        return (int) (value * getResources().getDisplayMetrics().density);
    }

    private LinearLayout vertical() {
        LinearLayout layout = new LinearLayout(this);
        layout.setOrientation(LinearLayout.VERTICAL);
        return layout;
    }

    private TextView text(String value, int size, int color) {
        TextView view = new TextView(this);
        view.setText(value);
        view.setTextSize(size);
        view.setTextColor(color);
        view.setPadding(0, dp(4), 0, dp(4));
        return view;
    }

    private static GradientDrawable rounded(int color, int radius) {
        GradientDrawable shape = new GradientDrawable();
        shape.setColor(color);
        shape.setCornerRadius(radius);
        return shape;
    }

    private Button button(String label, int color, View.OnClickListener action) {
        Button button = new Button(this);
        button.setText(label);
        button.setAllCaps(false);
        button.setTextColor(Color.WHITE);
        button.setBackground(new RippleDrawable(ColorStateList.valueOf(0x55FFFFFF), rounded(color, dp(10)), null));
        button.setOnClickListener(action);
        LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(-1, -2);
        params.topMargin = dp(8);
        button.setLayoutParams(params);
        return button;
    }

    private LinearLayout card(LinearLayout parent, String title) {
        LinearLayout card = vertical();
        card.setPadding(dp(14), dp(10), dp(14), dp(14));
        card.setBackground(rounded(0xFF222533, dp(14)));
        card.addView(text(title, 18, Color.WHITE));
        LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(-1, -2);
        params.topMargin = dp(12);
        parent.addView(card, params);
        return card;
    }

    private static void toggle(View view) {
        view.setVisibility(view.getVisibility() == View.VISIBLE ? View.GONE : View.VISIBLE);
    }

    private void fillSpinner(Spinner spinner) {
        PackageManager pm = getPackageManager();
        Intent query = new Intent(Intent.ACTION_MAIN).addCategory(Intent.CATEGORY_LAUNCHER);
        List<ResolveInfo> apps = pm.queryIntentActivities(query, 0);
        apps.sort((a, b) -> a.loadLabel(pm).toString().compareToIgnoreCase(b.loadLabel(pm).toString()));

        List<String> labels = new ArrayList<>();
        labels.add("Select Stardew Valley");
        packages.add(null);
        int selected = 0;
        String saved = getPreferences(MODE_PRIVATE).getString("game", STARDEW);
        for (ResolveInfo app : apps) {
            String name = app.activityInfo.packageName;
            if (name.equals(getPackageName()) || packages.contains(name)) continue;
            if (name.equals(saved)) selected = packages.size();
            packages.add(name);
            labels.add(app.loadLabel(pm).toString());
        }

        ArrayAdapter<String> adapter = new ArrayAdapter<>(this, android.R.layout.simple_spinner_item, labels);
        adapter.setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item);
        spinner.setAdapter(adapter);
        spinner.setSelection(selected);
        spinner.setOnItemSelectedListener(new AdapterView.OnItemSelectedListener() {
            @Override
            public void onItemSelected(AdapterView<?> parent, View view, int position, long id) {
                select(packages.get(position));
            }

            @Override
            public void onNothingSelected(AdapterView<?> parent) {
            }
        });
    }

    private void select(String name) {
        game = name;
        play.setEnabled(name != null);
        play.setAlpha(name != null ? 1f : 0.4f);
        if (name == null) {
            gameText.setText("");
            return;
        }
        getPreferences(MODE_PRIVATE).edit().putString("game", name).apply();
        gameText.setText("Unpacking game code...");
        worker.execute(() -> {
            String report = GameInspector.inspect(getPackageManager(), name, getFilesDir(), getCacheDir());
            runOnUiThread(() -> gameText.setText(report));
        });
    }

    private void play() {
        if (game == null) return;
        GameLauncher.crashFile(this).delete();
        ModHost.statusFile(this).delete();
        ModHost.errorsFile(this).delete();
        ModHost.modsFile(this).delete();
        getPreferences(MODE_PRIVATE).edit().putLong("played", System.currentTimeMillis()).apply();
        String selected = game;
        play.setEnabled(false);
        worker.execute(() -> {
            backUp();
            runOnUiThread(() -> {
                play.setEnabled(true);
                startActivity(new Intent().setClassName(this, GameLauncher.ACTIVITY)
                        .putExtra("game", selected)
                        .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK));
            });
        });
    }

    @Override
    protected void onResume() {
        super.onResume();
        updater.resume();
        worker.execute(this::backUp);
        showMods();
        long played = getPreferences(MODE_PRIVATE).getLong("played", 0);
        StringBuilder out = new StringBuilder();
        boolean crashed = false;
        ActivityManager manager = getSystemService(ActivityManager.class);
        for (ApplicationExitInfo exit : manager.getHistoricalProcessExitReasons(null, 0, 5)) {
            if (exit.getTimestamp() >= played && played > 0 && exit.getProcessName().endsWith(":game")) {
                crashed = exit.getReason() == ApplicationExitInfo.REASON_CRASH
                        || exit.getReason() == ApplicationExitInfo.REASON_CRASH_NATIVE;
                out.append("Game closed: reason ").append(exit.getReason())
                        .append(", status ").append(exit.getStatus())
                        .append(' ').append(exit.getDescription()).append('\n');
                if (exit.getReason() == ApplicationExitInfo.REASON_CRASH_NATIVE) {
                    File count = RuntimePatcher.countFile(this);
                    if (count.isFile()) {
                        try {
                            out.append("Runtime files replaced: ")
                                    .append(new String(Files.readAllBytes(count.toPath()), StandardCharsets.UTF_8))
                                    .append('\n');
                        } catch (IOException e) {
                            out.append(e.getMessage()).append('\n');
                        }
                    }
                    out.append(CrashReport.read(exit));
                }
                break;
            }
        }
        File status = ModHost.statusFile(this);
        if (status.isFile()) {
            try {
                out.append(new String(Files.readAllBytes(status.toPath()), StandardCharsets.UTF_8)).append('\n');
            } catch (IOException e) {
                out.append(e.getMessage()).append('\n');
            }
        }
        File loaded = ModHost.modsFile(this);
        if (loaded.isFile()) {
            try {
                out.append(new String(Files.readAllBytes(loaded.toPath()), StandardCharsets.UTF_8)).append('\n');
            } catch (IOException e) {
                out.append(e.getMessage()).append('\n');
            }
        }
        File errors = ModHost.errorsFile(this);
        if (errors.isFile() && (crashed || GameLauncher.crashFile(this).isFile())) {
            try {
                out.append("Errors inside the game:\n")
                        .append(new String(Files.readAllBytes(errors.toPath()), StandardCharsets.UTF_8));
            } catch (IOException e) {
                out.append(e.getMessage()).append('\n');
            }
        }
        File crash = GameLauncher.crashFile(this);
        if (crash.isFile()) {
            try {
                out.append(new String(Files.readAllBytes(crash.toPath()), StandardCharsets.UTF_8));
            } catch (IOException e) {
                out.append(e.getMessage());
            }
        }
        crashText.setText(out.length() == 0 ? "Nothing logged yet" : out.substring(Math.max(0, out.length() - 100000)));
        if (crashed) crashText.setVisibility(View.VISIBLE);
    }

    private void exportGameFiles() {
        String name = game;
        if (name == null) {
            Toast.makeText(this, "Select the game first", Toast.LENGTH_SHORT).show();
            return;
        }
        worker.execute(() -> {
            String message = "Saved to Download/StarModding";
            try {
                File folder = new File(new File(getFilesDir(), "game"), name);
                for (String file : new String[]{"StardewValley.dll", "StardewValley.GameData.dll"}) {
                    exportToDownloads(new File(folder, file));
                }
            } catch (IOException | RuntimeException e) {
                message = "Export failed: " + e.getMessage();
            }
            String result = message;
            runOnUiThread(() -> Toast.makeText(this, result, Toast.LENGTH_LONG).show());
        });
    }

    private void exportToDownloads(File source) throws IOException {
        if (!source.isFile()) throw new IOException(source.getName() + " has not been unpacked");
        ContentValues values = new ContentValues();
        values.put(MediaStore.MediaColumns.DISPLAY_NAME, source.getName());
        values.put(MediaStore.MediaColumns.MIME_TYPE, "application/octet-stream");
        values.put(MediaStore.MediaColumns.RELATIVE_PATH, Environment.DIRECTORY_DOWNLOADS + "/StarModding");
        Uri target = getContentResolver().insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, values);
        if (target == null) throw new IOException("Could not create " + source.getName());
        try (OutputStream out = getContentResolver().openOutputStream(target)) {
            Files.copy(source.toPath(), out);
        }
    }

    private void pickMods() {
        Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        intent.setType("*/*");
        intent.putExtra(Intent.EXTRA_ALLOW_MULTIPLE, true);
        startActivityForResult(intent, PICK_MODS);
    }

    @Override
    protected void onActivityResult(int request, int result, Intent data) {
        super.onActivityResult(request, result, data);
        if (request != PICK_MODS || result != RESULT_OK || data == null) return;

        List<Uri> uris = new ArrayList<>();
        ClipData clip = data.getClipData();
        if (clip != null) {
            for (int i = 0; i < clip.getItemCount(); i++) uris.add(clip.getItemAt(i).getUri());
        } else if (data.getData() != null) {
            uris.add(data.getData());
        }

        resultText.setText("Adding mods...");
        worker.execute(() -> {
            StringBuilder log = new StringBuilder();
            for (Uri uri : uris) {
                try {
                    int count = ModInstaller.install(getContentResolver().openInputStream(uri), getCacheDir(), modsDir());
                    File[] added = modsDir().listFiles();
                    if (added != null) {
                        for (File folder : added) ModInstaller.delete(new File(disabledDir(), folder.getName()));
                    }
                    log.append("Added ").append(count).append(" mod(s)\n");
                } catch (Exception e) {
                    log.append("Failed: ").append(e.getMessage()).append('\n');
                }
            }
            runOnUiThread(() -> {
                resultText.setText(log.toString());
                showMods();
            });
        });
    }

    private File modsDir() {
        return new File(getExternalFilesDir(null), "Mods");
    }

    private File disabledDir() {
        return new File(getExternalFilesDir(null), "DisabledMods");
    }

    private void showMods() {
        worker.execute(() -> {
            List<ModInstaller.Info> mods = ModInstaller.scan(modsDir(), true);
            mods.addAll(ModInstaller.scan(disabledDir(), false));
            mods.sort((a, b) -> a.name.compareToIgnoreCase(b.name));
            runOnUiThread(() -> drawMods(mods));
        });
    }

    private void drawMods(List<ModInstaller.Info> mods) {
        modList.removeAllViews();
        long enabled = mods.stream().filter(mod -> mod.enabled).count();
        modList.addView(text(mods.isEmpty() ? "No mods added yet" : enabled + " of " + mods.size() + " enabled", 13, MUTED));
        for (ModInstaller.Info mod : mods) {
            LinearLayout row = new LinearLayout(this);
            row.setGravity(Gravity.CENTER_VERTICAL);
            row.setPadding(0, dp(8), 0, dp(8));

            LinearLayout labels = vertical();
            labels.addView(text(mod.name, 16, mod.enabled ? Color.WHITE : MUTED));
            String detail = (mod.version == null ? "" : "v" + mod.version + "  ")
                    + (mod.author == null ? "" : "by " + mod.author);
            labels.addView(text(detail, 12, MUTED));
            if (mod.enabled) {
                List<String> missing = new ArrayList<>();
                for (String id : mod.requires) {
                    if (mods.stream().noneMatch(other -> other.enabled && id.equalsIgnoreCase(other.id))) missing.add(id);
                }
                if (!missing.isEmpty()) {
                    labels.addView(text("\u26A0 Needs: " + String.join(", ", missing), 12, 0xFFFFB454));
                }
            }
            row.addView(labels, new LinearLayout.LayoutParams(0, -2, 1));

            Switch toggle = new Switch(this);
            toggle.setChecked(mod.enabled);
            toggle.setContentDescription("Enable " + mod.name);
            toggle.setOnCheckedChangeListener((view, checked) -> setEnabled(mod, checked));
            row.addView(toggle);

            Button remove = button("\u2715", 0xFF8E3440, v -> confirmRemove(mod));
            remove.setContentDescription("Remove " + mod.name);
            LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(dp(48), dp(48));
            params.leftMargin = dp(8);
            row.addView(remove, params);
            modList.addView(row);
        }
    }

    private void setEnabled(ModInstaller.Info mod, boolean enabled) {
        worker.execute(() -> {
            File parent = enabled ? modsDir() : disabledDir();
            parent.mkdirs();
            boolean moved = mod.folder.renameTo(new File(parent, mod.folder.getName()));
            runOnUiThread(() -> {
                if (!moved) Toast.makeText(this, "Could not move " + mod.name, Toast.LENGTH_SHORT).show();
                showMods();
            });
        });
    }

    private void confirmRemove(ModInstaller.Info mod) {
        new AlertDialog.Builder(this)
                .setTitle("Remove " + mod.name + "?")
                .setMessage("This deletes the mod's folder, including its settings.")
                .setNegativeButton("Cancel", null)
                .setPositiveButton("Remove", (dialog, which) -> worker.execute(() -> {
                    ModInstaller.delete(mod.folder);
                    runOnUiThread(this::showMods);
                }))
                .show();
    }

    @Override
    protected void onDestroy() {
        worker.shutdown();
        updater.destroy();
        super.onDestroy();
    }
}
