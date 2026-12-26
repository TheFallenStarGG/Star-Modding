package com.starmodding.app;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.ClipboardManager;
import android.content.ContentValues;
import android.Manifest;
import android.os.Environment;
import android.provider.MediaStore;
import android.content.res.ColorStateList;
import android.graphics.Color;
import android.graphics.Typeface;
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
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.Spinner;
import android.widget.TextView;

import org.json.JSONException;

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
    private static final int MICROPHONE = 2;
    private static final String STARDEW = "com.chucklefish.stardewvalley";

    private final ExecutorService worker = Executors.newSingleThreadExecutor();
    private final List<String> packages = new ArrayList<>();
    private TextView gameText;
    private static final int NIGHT = 0xFF121731;
    private static final int PANEL = 0xFF1D2447;
    private static final int RAISED = 0xFF2B3461;
    private static final int GOLD = 0xFFFFC940;
    private static final int TEAL = 0xFF2F7D78;
    private static final int MUTED = 0xFFA9B4D6;
    private static final int DANGER = 0xFFFF8F8F;

    private TextView backupText;
    private Button backupAllow;

    private LinearLayout modList;
    private Button play;
    private TextView resultText;
    private TextView crashText;
    private String game;
    private LinearLayout keyList;
    private boolean askedMicrophone;
    private Updater updater;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);

        getWindow().setBackgroundDrawable(new ColorDrawable(NIGHT));
        getWindow().setStatusBarColor(NIGHT);
        getWindow().setNavigationBarColor(NIGHT);
        LinearLayout column = vertical();
        column.setPadding(dp(16), dp(16), dp(16), dp(32));
        column.addView(header());

        LinearLayout gameCard = card(column, "Game");
        Spinner spinner = new Spinner(this);
        spinner.setMinimumHeight(dp(48));
        FrameLayout field = new FrameLayout(this);
        field.setBackground(rounded(RAISED, dp(12)));
        field.addView(spinner, new FrameLayout.LayoutParams(-1, -2));
        gameCard.addView(field, spaced());

        play = button("\u25B6  Play", GOLD, v -> play());
        play.setTextColor(NIGHT);
        play.setTextSize(20);
        play.setTypeface(null, Typeface.BOLD);
        play.setMinimumHeight(dp(60));
        play.setEnabled(false);
        play.setAlpha(0.4f);
        gameCard.addView(play);

        gameText = text("", 12, MUTED);
        gameText.setTextIsSelectable(true);
        gameText.setVisibility(View.GONE);
        gameCard.addView(link("Game details", v -> toggle(gameText)));
        gameCard.addView(gameText);

        LinearLayout modsCard = card(column, "Mods");
        modsCard.addView(button("+  Add mods (.zip)", TEAL, v -> pickMods()));
        resultText = text("", 13, MUTED);
        resultText.setVisibility(View.GONE);
        modsCard.addView(resultText);
        modList = vertical();
        modsCard.addView(modList);

        LinearLayout keyCard = card(column, "Keybinds");
        keyList = vertical();
        keyList.setVisibility(View.GONE);
        keyCard.addView(button("Show or hide all keybinds", RAISED, v -> {
            toggle(keyList);
            showKeybinds();
        }));
        keyCard.addView(keyList);

        LinearLayout backupCard = card(column, "Backup");
        backupText = text("", 13, MUTED);
        backupCard.addView(backupText);
        backupAllow = button("Turn on backups", TEAL, v -> openBackupAccess());
        backupCard.addView(backupAllow);

        LinearLayout logCard = card(column, "Last session");
        crashText = text("", 12, MUTED);
        crashText.setTypeface(Typeface.MONOSPACE);
        crashText.setTextIsSelectable(true);
        crashText.setVisibility(View.GONE);
        LinearLayout logButtons = new LinearLayout(this);
        logButtons.addView(button("Show or hide log", RAISED, v -> toggle(crashText)),
                new LinearLayout.LayoutParams(0, -2, 1));
        LinearLayout.LayoutParams copy = new LinearLayout.LayoutParams(0, -2, 1);
        copy.leftMargin = dp(8);
        logButtons.addView(button("Copy log", RAISED, v -> {
            getSystemService(ClipboardManager.class)
                    .setPrimaryClip(ClipData.newPlainText("Star Modding log", crashText.getText()));
            Toast.makeText(this, "Log copied", Toast.LENGTH_SHORT).show();
        }), copy);
        logCard.addView(logButtons, spaced());
        logCard.addView(crashText);

        LinearLayout toolsCard = card(column, null);
        LinearLayout tools = vertical();
        tools.setVisibility(View.GONE);
        toolsCard.addView(link("Advanced tools", v -> toggle(tools)));
        toolsCard.addView(tools);
        File verbose = new File(getCodeCacheDir(), "verbose.txt");
        Switch detailed = new Switch(this);
        detailed.setText("Detailed logging (applies next launch)");
        detailed.setTextColor(Color.WHITE);
        detailed.setMinimumHeight(dp(48));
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
        tools.addView(button("Export game DLLs", RAISED, v -> exportGameFiles()));
        EditText command = new EditText(this);
        command.setHint("Console command, e.g. help");
        command.setSingleLine(true);
        command.setTextSize(15);
        command.setTextColor(Color.WHITE);
        command.setHintTextColor(MUTED);
        command.setBackground(rounded(NIGHT, dp(12)));
        command.setPadding(dp(14), dp(12), dp(14), dp(12));
        tools.addView(command, spaced());
        tools.addView(button("Send command", RAISED, v -> {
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
                .setPositiveButton("Allow", (dialog, which) -> openBackupAccess())
                .show();
    }

    private void openBackupAccess() {
        startActivity(new Intent(Settings.ACTION_MANAGE_APP_ALL_FILES_ACCESS_PERMISSION,
                Uri.parse("package:" + getPackageName())));
    }

    private void backUp() {
        String error = Backup.run(getApplicationContext());
        runOnUiThread(() -> showBackup(error));
    }

    private void showBackup(String error) {
        boolean allowed = Backup.allowed();
        backupAllow.setVisibility(allowed ? View.GONE : View.VISIBLE);
        if (!allowed) {
            backupText.setTextColor(GOLD);
            backupText.setText("Backups are off. Uninstalling the app would delete your farms and mods.");
        } else if (error != null) {
            backupText.setTextColor(DANGER);
            backupText.setText("Backup failed: " + error);
        } else {
            backupText.setTextColor(MUTED);
            backupText.setText("Your farms and mods are backed up to Download/StarModding.");
        }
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

    private LinearLayout.LayoutParams spaced() {
        LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(-1, -2);
        params.topMargin = dp(8);
        return params;
    }

    private Button button(String label, int color, View.OnClickListener action) {
        Button button = new Button(this);
        button.setText(label);
        button.setAllCaps(false);
        button.setTextSize(15);
        button.setTextColor(Color.WHITE);
        button.setStateListAnimator(null);
        button.setMinimumHeight(dp(48));
        button.setBackground(new RippleDrawable(ColorStateList.valueOf(0x55FFFFFF), rounded(color, dp(12)), null));
        button.setOnClickListener(action);
        button.setLayoutParams(spaced());
        return button;
    }

    private Button link(String label, View.OnClickListener action) {
        Button link = button(label, Color.TRANSPARENT, action);
        link.setTextColor(MUTED);
        link.setGravity(Gravity.CENTER_VERTICAL | Gravity.START);
        link.setPadding(0, 0, 0, 0);
        return link;
    }

    private View header() {
        LinearLayout header = new LinearLayout(this);
        header.setGravity(Gravity.CENTER_VERTICAL);
        header.setPadding(dp(16), dp(18), dp(16), dp(18));
        GradientDrawable sky = new GradientDrawable(GradientDrawable.Orientation.TL_BR,
                new int[]{0xFF1E2458, TEAL});
        sky.setCornerRadius(dp(20));
        header.setBackground(sky);

        ImageView icon = new ImageView(this);
        icon.setImageResource(R.drawable.icon_art);
        icon.setScaleType(ImageView.ScaleType.CENTER_CROP);
        icon.setBackground(rounded(NIGHT, dp(16)));
        icon.setClipToOutline(true);
        header.addView(icon, new LinearLayout.LayoutParams(dp(72), dp(72)));

        LinearLayout labels = vertical();
        labels.setPadding(dp(14), 0, 0, 0);
        TextView title = text("Star Modding", 26, GOLD);
        title.setTypeface(null, Typeface.BOLD);
        labels.addView(title);
        labels.addView(text("Mods for Stardew Valley", 14, Color.WHITE));
        header.addView(labels, new LinearLayout.LayoutParams(0, -2, 1));
        return header;
    }

    private LinearLayout card(LinearLayout parent, String title) {
        LinearLayout card = vertical();
        card.setPadding(dp(16), dp(12), dp(16), dp(16));
        card.setBackground(rounded(PANEL, dp(18)));
        if (title != null) {
            TextView heading = text(title, 18, Color.WHITE);
            heading.setTypeface(null, Typeface.BOLD);
            card.addView(heading);
        }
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

    private void showKeybinds() {
        if (keyList.getVisibility() != View.VISIBLE) return;
        worker.execute(() -> {
            List<ModInstaller.Info> mods = ModInstaller.scan(modsDir(), true);
            mods.removeIf(mod -> !mod.code || mod.id == null);
            mods.sort((a, b) -> a.name.compareToIgnoreCase(b.name));
            List<String> names = new ArrayList<>();
            List<String> details = new ArrayList<>();
            for (ModInstaller.Info mod : mods) {
                File file = new File(new File(getExternalFilesDir(null), "Keybinds"), mod.id + ".json");
                String detail;
                if (!file.isFile()) {
                    detail = "Not read yet. Play once with this mod enabled.";
                } else {
                    try {
                        List<String> lines = ModInstaller.keybinds(file);
                        detail = lines.isEmpty() ? "No keybinds in its settings" : String.join("\n", lines);
                    } catch (IOException | JSONException e) {
                        detail = "Could not read: " + e.getMessage();
                    }
                }
                names.add(mod.name);
                details.add(detail);
            }
            runOnUiThread(() -> {
                keyList.removeAllViews();
                keyList.addView(text("Keys built into a mod without a setting are not listed.", 12, MUTED));
                for (int i = 0; i < names.size(); i++) {
                    TextView name = text(names.get(i), 15, GOLD);
                    name.setTypeface(null, Typeface.BOLD);
                    keyList.addView(name, spaced());
                    TextView detail = text(details.get(i), 13, Color.WHITE);
                    detail.setTextIsSelectable(true);
                    keyList.addView(detail);
                }
            });
        });
    }

    private void play() {
        if (game == null) return;
        if (!askedMicrophone
                && checkSelfPermission(Manifest.permission.RECORD_AUDIO) != PackageManager.PERMISSION_GRANTED
                && ModInstaller.usesMicrophone(modsDir())) {
            askedMicrophone = true;
            requestPermissions(new String[]{Manifest.permission.RECORD_AUDIO}, MICROPHONE);
            return;
        }
        GameLauncher.crashFile(this).delete();
        ModHost.statusFile(this).delete();
        ModHost.errorsFile(this).delete();
        ModHost.modsFile(this).delete();
        getPreferences(MODE_PRIVATE).edit().putLong("played", System.currentTimeMillis()).apply();
        String selected = game;
        play.setEnabled(false);
        play.setText("Starting...");
        worker.execute(() -> {
            backUp();
            runOnUiThread(() -> {
                play.setEnabled(true);
                play.setText("\u25B6  Play");
                startActivity(new Intent().setClassName(this, GameLauncher.ACTIVITY)
                        .putExtra("game", selected)
                        .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK));
            });
        });
    }

    @Override
    public void onRequestPermissionsResult(int request, String[] permissions, int[] results) {
        super.onRequestPermissionsResult(request, permissions, results);
        if (request == MICROPHONE) play();
    }

    @Override
    protected void onResume() {
        super.onResume();
        updater.resume();
        worker.execute(this::backUp);
        showMods();
        showKeybinds();
        long played = getPreferences(MODE_PRIVATE).getLong("played", 0);
        StringBuilder out = new StringBuilder();
        boolean crashed = false;
        ActivityManager manager = getSystemService(ActivityManager.class);
        for (ApplicationExitInfo exit : manager.getHistoricalProcessExitReasons(null, 0, 5)) {
            if (exit.getTimestamp() >= played && played > 0 && exit.getProcessName().endsWith(":game")) {
                crashed = exit.getReason() == ApplicationExitInfo.REASON_CRASH
                        || exit.getReason() == ApplicationExitInfo.REASON_CRASH_NATIVE
                        || exit.getReason() == ApplicationExitInfo.REASON_ANR;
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
                if (exit.getReason() == ApplicationExitInfo.REASON_ANR) {
                    out.append(CrashReport.mainThread(exit));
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

        resultText.setVisibility(View.VISIBLE);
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
        TextView summary = text(mods.isEmpty()
                ? "No mods yet. Tap Add mods and pick one or more .zip files."
                : enabled + " of " + mods.size() + " enabled", 13, MUTED);
        summary.setPadding(0, dp(12), 0, dp(4));
        modList.addView(summary);
        for (ModInstaller.Info mod : mods) {
            LinearLayout row = vertical();
            row.setPadding(dp(12), dp(10), dp(12), dp(6));
            row.setBackground(rounded(RAISED, dp(14)));

            LinearLayout top = new LinearLayout(this);
            top.setGravity(Gravity.CENTER_VERTICAL);
            LinearLayout labels = vertical();
            labels.addView(text(mod.name, 16, mod.enabled ? Color.WHITE : MUTED));
            String detail = (mod.version == null ? "" : "v" + mod.version + "  ")
                    + (mod.author == null ? "" : "by " + mod.author);
            labels.addView(text(detail, 12, MUTED));
            top.addView(labels, new LinearLayout.LayoutParams(0, -2, 1));

            Switch toggle = new Switch(this);
            toggle.setChecked(mod.enabled);
            toggle.setMinimumHeight(dp(48));
            toggle.setContentDescription("Enable " + mod.name);
            toggle.setOnCheckedChangeListener((view, checked) -> setEnabled(mod, checked));
            top.addView(toggle);
            row.addView(top);

            if (mod.enabled) {
                List<String> missing = new ArrayList<>();
                for (String id : mod.requires) {
                    if (mods.stream().noneMatch(other -> other.enabled && id.equalsIgnoreCase(other.id))) missing.add(id);
                }
                if (!missing.isEmpty()) {
                    row.addView(text("\u26A0 Needs: " + String.join(", ", missing), 12, GOLD));
                }
            }

            Button remove = link("Remove", v -> confirmRemove(mod));
            remove.setTextColor(DANGER);
            remove.setTextSize(13);
            remove.setContentDescription("Remove " + mod.name);
            row.addView(remove, new LinearLayout.LayoutParams(-2, dp(48)));
            modList.addView(row, spaced());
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
