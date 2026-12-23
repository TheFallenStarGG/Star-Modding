package com.starmodding.app;

import android.app.Activity;
import android.app.ActivityManager;
import android.app.ApplicationExitInfo;
import android.content.ClipData;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.content.pm.ResolveInfo;
import android.net.Uri;
import android.os.Bundle;
import android.view.View;
import android.widget.AdapterView;
import android.widget.ArrayAdapter;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.Spinner;
import android.widget.TextView;

import java.io.File;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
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
    private TextView modsText;
    private TextView resultText;
    private TextView crashText;
    private String game;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);

        LinearLayout column = new LinearLayout(this);
        column.setOrientation(LinearLayout.VERTICAL);
        int pad = (int) (16 * getResources().getDisplayMetrics().density);
        column.setPadding(pad, pad, pad, pad);

        TextView title = new TextView(this);
        title.setText("Star Modding");
        title.setTextSize(24);
        column.addView(title);

        Spinner spinner = new Spinner(this);
        column.addView(spinner);

        gameText = new TextView(this);
        gameText.setTextIsSelectable(true);
        column.addView(gameText);

        Button add = new Button(this);
        add.setText("Add mods");
        add.setOnClickListener(v -> pickMods());
        column.addView(add);

        Button play = new Button(this);
        play.setText("Play");
        play.setOnClickListener(v -> play());
        column.addView(play);

        crashText = new TextView(this);
        crashText.setTextIsSelectable(true);
        column.addView(crashText);

        resultText = new TextView(this);
        column.addView(resultText);

        modsText = new TextView(this);
        column.addView(modsText);

        ScrollView scroll = new ScrollView(this);
        scroll.addView(column);
        FrameLayout root = new FrameLayout(this);
        root.setFitsSystemWindows(true);
        root.addView(scroll);
        setContentView(root);

        fillSpinner(spinner);
        showMods();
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
        startActivity(new Intent().setClassName(this, GameLauncher.ACTIVITY)
                .putExtra("game", game)
                .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK));
    }

    @Override
    protected void onResume() {
        super.onResume();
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
        crashText.setText(out);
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

    private void showMods() {
        worker.execute(() -> {
            String list = ModInstaller.list(modsDir());
            runOnUiThread(() -> modsText.setText(list));
        });
    }

    @Override
    protected void onDestroy() {
        worker.shutdown();
        super.onDestroy();
    }
}
