package com.starmodding.app;

import java.nio.file.StandardCopyOption;
import java.io.InputStream;
import android.provider.DocumentsContract.Document;
import android.provider.DocumentsContract;
import android.database.Cursor;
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
import android.widget.BaseAdapter;
import android.widget.HorizontalScrollView;
import android.widget.ListView;
import android.text.Editable;
import android.text.TextUtils;
import android.text.TextWatcher;
import android.view.ViewGroup;
import android.view.inputmethod.InputMethodManager;
import android.view.WindowManager;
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
import java.util.HashMap;
import java.util.HashSet;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import java.util.List;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

public class MainActivity extends Activity {
    private static final int PICK_MODS = 1;
    private static final int MICROPHONE = 2;
    private static final String STARDEW = "com.chucklefish.stardewvalley";

    private static final int NIGHT = 0xFF121731;
    private static final int PANEL = 0xFF1D2447;
    private static final int RAISED = 0xFF2B3461;
    private static final int GOLD = 0xFFFFC940;
    private static final int TEAL = 0xFF2F7D78;
    private static final int MUTED = 0xFFA9B4D6;
    private static final int DANGER = 0xFFFF8F8F;
    private static final int[] TILES = {0xFF2F7D78, 0xFF6A5AAE, 0xFFA65D7B, 0xFF3F6FB0, 0xFF8A6D3B, 0xFF4F8A53};

    private static final int HOME = 0;
    private static final int MODS = 1;
    private static final int KEYS = 2;
    private static final int MORE = 4;
    private static final int RESULTS = 3;
    private static final int PICK_FOLDER = 4201;

    private static final int ALL = 0;
    private static final int ON = 1;
    private static final int OFF = 2;
    private static final int NEEDS = 3;

    private final ExecutorService worker = Executors.newSingleThreadExecutor();
    private final List<String> packages = new ArrayList<>();
    private final View[] pages = new View[5];
    private final TextView[] tabs = new TextView[5];
    private final TextView[] chips = new TextView[4];

    private final List<ModInstaller.Info> allMods = new ArrayList<>();
    private final List<ModInstaller.Info> shownMods = new ArrayList<>();
    private final Map<ModInstaller.Info, List<String>> missing = new HashMap<>();
    private final List<KeyEntry> allKeys = new ArrayList<>();
    private final List<KeyEntry> shownKeys = new ArrayList<>();
    private final Set<String> openKeys = new HashSet<>();

    private final BaseAdapter modAdapter = new ModAdapter();
    private final BaseAdapter keyAdapter = new KeyAdapter();

    private int filter = ALL;
    private EditText modSearch;
    private EditText keySearch;
    private TextView modEmpty;
    private TextView keyEmpty;
    private TextView modCount;
    private TextView modProblem;
    private TextView crashNotice;
    private TextView backupNotice;

    private TextView gameText;
    private TextView backupText;
    private Button backupAllow;
    private Button play;
    private TextView resultText;
    private LinearLayout results;
    private TextView crashText;
    private String game;
    private Updater updater;
    private boolean askedMicrophone;

    private static final class KeyEntry {
        String name;
        String id;
        String detail;
        int count;
    }

    private static final class ModRow {
        TextView tile;
        TextView name;
        TextView detail;
        Switch toggle;
    }

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);

        getWindow().setBackgroundDrawable(new ColorDrawable(NIGHT));
        getWindow().setStatusBarColor(NIGHT);
        getWindow().setNavigationBarColor(PANEL);
        getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE
                | WindowManager.LayoutParams.SOFT_INPUT_STATE_HIDDEN);

        FrameLayout content = new FrameLayout(this);
        pages[HOME] = homePage();
        pages[MODS] = modsPage();
        pages[KEYS] = keysPage();
        pages[MORE] = morePage();
        pages[RESULTS] = resultsPage();
        for (View page : pages) content.addView(page, new FrameLayout.LayoutParams(-1, -1));

        LinearLayout root = vertical();
        root.setFitsSystemWindows(true);
        root.addView(content, new LinearLayout.LayoutParams(-1, 0, 1));
        root.addView(navigation(), new LinearLayout.LayoutParams(-1, -2));
        setContentView(root);
        showPage(state == null ? HOME : state.getInt("page", HOME));

        updater = new Updater(this);
        updater.start();

        askForBackupAccess();
    }

    @Override
    protected void onSaveInstanceState(Bundle state) {
        super.onSaveInstanceState(state);
        for (int i = 0; i < pages.length; i++) {
            if (pages[i].getVisibility() == View.VISIBLE) state.putInt("page", i);
        }
    }

    private View navigation() {
        LinearLayout bar = new LinearLayout(this);
        bar.setBackgroundColor(PANEL);
        bar.setPadding(dp(8), dp(8), dp(8), dp(8));
        String[] names = {"Home", "Mods", "Keybinds", "Results", "More"};
        for (int i = 0; i < names.length; i++) {
            int page = i;
            tabs[i] = text(names[i], 14, MUTED);
            tabs[i].setGravity(Gravity.CENTER);
            tabs[i].setMinHeight(dp(48));
            tabs[i].setOnClickListener(v -> showPage(page));
            bar.addView(tabs[i], new LinearLayout.LayoutParams(0, -2, 1));
        }
        return bar;
    }

    private void showPage(int page) {
        if (page == RESULTS) showResults();
        for (int i = 0; i < pages.length; i++) {
            boolean selected = i == page;
            pages[i].setVisibility(selected ? View.VISIBLE : View.GONE);
            tabs[i].setSelected(selected);
            tabs[i].setTextColor(selected ? NIGHT : MUTED);
            tabs[i].setTypeface(null, selected ? Typeface.BOLD : Typeface.NORMAL);
            tabs[i].setBackground(rounded(selected ? GOLD : Color.TRANSPARENT, dp(24)));
        }
        View focused = getCurrentFocus();
        if (focused != null) {
            focused.clearFocus();
            getSystemService(InputMethodManager.class).hideSoftInputFromWindow(focused.getWindowToken(), 0);
        }
    }

    private View homePage() {
        LinearLayout column = vertical();
        column.setPadding(dp(16), dp(16), dp(16), dp(24));
        column.addView(header());

        Spinner spinner = new Spinner(this);
        spinner.setMinimumHeight(dp(48));
        FrameLayout field = new FrameLayout(this);
        field.setBackground(rounded(RAISED, dp(12)));
        field.addView(spinner, new FrameLayout.LayoutParams(-1, -2));
        column.addView(field, margin(16));

        play = button("\u25B6  Play", GOLD, v -> play());
        play.setTextColor(NIGHT);
        play.setTextSize(24);
        play.setTypeface(null, Typeface.BOLD);
        play.setMinimumHeight(dp(76));
        play.setEnabled(false);
        play.setAlpha(0.4f);
        column.addView(play, margin(12));

        crashNotice = notice("The game closed with an error. Tap to see the log.", DANGER, v -> showPage(MORE));
        column.addView(crashNotice, margin(12));

        modCount = notice("", Color.WHITE, v -> {
            setFilter(ALL);
            showPage(MODS);
        });
        modCount.setVisibility(View.VISIBLE);
        column.addView(modCount, margin(12));

        modProblem = notice("", GOLD, v -> {
            setFilter(NEEDS);
            showPage(MODS);
        });
        column.addView(modProblem, margin(8));

        backupNotice = notice("Backups are off. Tap to turn them on.", GOLD, v -> openBackupAccess());
        column.addView(backupNotice, margin(8));

        gameText = text("", 12, MUTED);
        gameText.setTextIsSelectable(true);
        gameText.setVisibility(View.GONE);
        column.addView(link("Game details", v -> toggle(gameText)));
        column.addView(gameText);

        fillSpinner(spinner);

        ScrollView scroll = new ScrollView(this);
        scroll.addView(column);
        return scroll;
    }

    private View modsPage() {
        LinearLayout page = vertical();
        page.setPadding(dp(16), dp(12), dp(16), 0);

        LinearLayout top = new LinearLayout(this);
        top.setGravity(Gravity.CENTER_VERTICAL);
        top.addView(title("Mods"), new LinearLayout.LayoutParams(0, -2, 1));
        Button add = button("+  Add mods", TEAL, v -> pickMods());
        add.setPadding(dp(18), 0, dp(18), 0);
        top.addView(add, new LinearLayout.LayoutParams(-2, -2));
        page.addView(top);
        page.addView(button("Use a mods folder on this phone", PANEL,
                v -> startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT_TREE), PICK_FOLDER)), margin(8));

        page.addView(button("Nexus Mods (testing)", PANEL,
                v -> startActivity(new Intent(this, NexusActivity.class))), margin(8));

        resultText = text("", 13, MUTED);
        resultText.setMaxLines(4);
        resultText.setVisibility(View.GONE);
        resultText.setOnClickListener(v -> v.setVisibility(View.GONE));
        page.addView(resultText);

        modSearch = search("Search mods", this::applyModFilter);
        page.addView(modSearch, margin(8));

        LinearLayout row = new LinearLayout(this);
        for (int i = 0; i < chips.length; i++) {
            int choice = i;
            chips[i] = text("", 13, MUTED);
            chips[i].setGravity(Gravity.CENTER);
            chips[i].setMinHeight(dp(40));
            chips[i].setPadding(dp(16), 0, dp(16), 0);
            chips[i].setOnClickListener(v -> setFilter(choice));
            LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(-2, -2);
            params.rightMargin = dp(8);
            row.addView(chips[i], params);
        }
        HorizontalScrollView chipScroll = new HorizontalScrollView(this);
        chipScroll.setHorizontalScrollBarEnabled(false);
        chipScroll.addView(row);
        page.addView(chipScroll, margin(8));

        modEmpty = text("", 14, MUTED);
        modEmpty.setGravity(Gravity.CENTER);
        page.addView(modEmpty, margin(24));

        ListView modList = list(modAdapter);
        modList.setFastScrollEnabled(false);
        page.addView(modList, new LinearLayout.LayoutParams(-1, 0, 1));
        return page;
    }

    private View keysPage() {
        LinearLayout page = vertical();
        page.setPadding(dp(16), dp(12), dp(16), 0);
        page.addView(title("Keybinds"));
        page.addView(text("Keys built into a mod without a setting are not listed.", 12, MUTED));
        keySearch = search("Search by mod, action or key", this::applyKeyFilter);
        page.addView(keySearch, margin(8));
        keyEmpty = text("", 14, MUTED);
        keyEmpty.setGravity(Gravity.CENTER);
        page.addView(keyEmpty, margin(24));
        LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(-1, 0, 1);
        params.topMargin = dp(8);
        page.addView(list(keyAdapter), params);
        return page;
    }

    private View resultsPage() {
        LinearLayout column = vertical();
        column.setPadding(dp(16), dp(12), dp(16), dp(24));
        column.addView(title("Load results"));
        column.addView(text("From the last time the game started. Tap a mod for details.", 12, MUTED));
        results = vertical();
        column.addView(results);
        ScrollView scroll = new ScrollView(this);
        scroll.addView(column);
        return scroll;
    }

    private void showResults() {
        worker.execute(() -> {
            List<String[]> rows = new ArrayList<>();
            try {
                File file = new File(getCodeCacheDir(), "results.txt");
                for (String line : Files.readAllLines(file.toPath(), StandardCharsets.UTF_8)) {
                    String[] parts = line.split("\t", 5);
                    if (parts.length == 5) rows.add(parts);
                }
            } catch (IOException ignored) {
            }
            rows.sort((a, b) -> {
                int order = Integer.compare(rank(a[0]), rank(b[0]));
                return order != 0 ? order : Long.compare(Long.parseLong(b[1]), Long.parseLong(a[1]));
            });
            runOnUiThread(() -> fillResults(rows));
        });
    }

    private static int rank(String state) {
        return state.equals("failed") ? 0 : state.equals("partial") ? 1 : 2;
    }

    private void fillResults(List<String[]> rows) {
        results.removeAllViews();
        if (rows.isEmpty()) results.addView(text("Nothing yet. Start the game once.", 14, MUTED), margin(12));
        for (String[] row : rows) {
            LinearLayout card = card(results, null);
            ((LinearLayout.LayoutParams) card.getLayoutParams()).topMargin = dp(8);
            card.addView(text(row[3], 16, Color.WHITE));
            boolean failed = row[0].equals("failed");
            boolean partial = row[0].equals("partial");
            String status = failed ? "Failed" : partial ? "Loaded with problems"
                    : row[0].equals("pack") ? "Content pack" : "Loaded";
            if (!row[1].equals("-1")) {
                status += " \u00b7 " + row[1] + " ms (rewrite " + row[2] + " ms)";
            }
            card.addView(text(status, 13, failed ? DANGER : partial ? GOLD : MUTED));
            TextView detail = text(row[4].replace('\u001f', '\n'), 12, MUTED);
            detail.setVisibility(View.GONE);
            card.addView(detail);
            card.setOnClickListener(v -> detail.setVisibility(
                    detail.getVisibility() == View.GONE ? View.VISIBLE : View.GONE));
        }
    }

    private View morePage() {
        LinearLayout column = vertical();
        column.setPadding(dp(16), dp(12), dp(16), dp(24));
        column.addView(title("More"));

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
        logCard.addView(button("Download full log (.txt)", TEAL, v -> downloadLog()), spaced());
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
        tint(detailed);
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
        EditText command = input("Console command, e.g. help");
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
        return scroll;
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
        backupNotice.setVisibility(allowed ? View.GONE : View.VISIBLE);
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

    private TextView title(String value) {
        TextView view = text(value, 26, Color.WHITE);
        view.setTypeface(null, Typeface.BOLD);
        return view;
    }

    private TextView notice(String value, int color, View.OnClickListener action) {
        TextView view = text(value, 15, color);
        view.setPadding(dp(16), dp(14), dp(16), dp(14));
        view.setBackground(pressable(PANEL, dp(14)));
        view.setOnClickListener(action);
        view.setVisibility(View.GONE);
        return view;
    }

    private EditText input(String hint) {
        EditText field = new EditText(this);
        field.setHint(hint);
        field.setSingleLine(true);
        field.setTextSize(15);
        field.setTextColor(Color.WHITE);
        field.setHintTextColor(MUTED);
        field.setBackground(rounded(RAISED, dp(12)));
        field.setPadding(dp(14), dp(12), dp(14), dp(12));
        return field;
    }

    private EditText search(String hint, Runnable changed) {
        EditText field = input(hint);
        field.addTextChangedListener(new TextWatcher() {
            @Override
            public void beforeTextChanged(CharSequence value, int start, int count, int after) {
            }

            @Override
            public void onTextChanged(CharSequence value, int start, int before, int count) {
            }

            @Override
            public void afterTextChanged(Editable value) {
                changed.run();
            }
        });
        return field;
    }

    private ListView list(BaseAdapter adapter) {
        ListView view = new ListView(this);
        view.setDivider(new ColorDrawable(Color.TRANSPARENT));
        view.setDividerHeight(dp(8));
        view.setSelector(new ColorDrawable(Color.TRANSPARENT));
        view.setClipToPadding(false);
        view.setPadding(0, 0, 0, dp(16));
        view.setFastScrollEnabled(true);
        view.setAdapter(adapter);
        return view;
    }

    private static GradientDrawable rounded(int color, int radius) {
        GradientDrawable shape = new GradientDrawable();
        shape.setColor(color);
        shape.setCornerRadius(radius);
        return shape;
    }

    private static RippleDrawable pressable(int color, int radius) {
        return new RippleDrawable(ColorStateList.valueOf(0x55FFFFFF), rounded(color, radius), rounded(Color.WHITE, radius));
    }

    private LinearLayout.LayoutParams spaced() {
        return margin(8);
    }

    private LinearLayout.LayoutParams margin(int top) {
        LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(-1, -2);
        params.topMargin = dp(top);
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
        button.setBackground(pressable(color, dp(12)));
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
        worker.execute(() -> {
            List<ModInstaller.Info> mods = ModInstaller.scan(modsDir(), true);
            mods.removeIf(mod -> !mod.code || mod.id == null);
            mods.sort((a, b) -> a.name.compareToIgnoreCase(b.name));
            List<KeyEntry> entries = new ArrayList<>();
            for (ModInstaller.Info mod : mods) {
                File file = new File(new File(getExternalFilesDir(null), "Keybinds"), mod.id + ".json");
                KeyEntry entry = new KeyEntry();
                entry.name = mod.name;
                entry.id = mod.id;
                if (!file.isFile()) {
                    entry.detail = "Not read yet. Play once with this mod enabled.";
                } else {
                    try {
                        List<String> lines = ModInstaller.keybinds(file);
                        entry.count = lines.size();
                        entry.detail = lines.isEmpty() ? "No keybinds in its settings" : String.join("\n", lines);
                    } catch (IOException | JSONException e) {
                        entry.detail = "Could not read: " + e.getMessage();
                    }
                }
                entries.add(entry);
            }
            entries.sort((a, b) -> Boolean.compare(a.count == 0, b.count == 0));
            runOnUiThread(() -> {
                allKeys.clear();
                allKeys.addAll(entries);
                applyKeyFilter();
            });
        });
    }

    private static boolean contains(String value, String wanted) {
        return value != null && value.toLowerCase(Locale.ROOT).contains(wanted);
    }

    private static String query(EditText field) {
        return field.getText().toString().trim().toLowerCase(Locale.ROOT);
    }

    private void applyKeyFilter() {
        String wanted = query(keySearch);
        shownKeys.clear();
        for (KeyEntry entry : allKeys) {
            if (contains(entry.name, wanted) || contains(entry.detail, wanted)) shownKeys.add(entry);
        }
        keyEmpty.setText(allKeys.isEmpty() ? "Enable a mod to see its keys here." : "Nothing matches that search.");
        keyEmpty.setVisibility(shownKeys.isEmpty() ? View.VISIBLE : View.GONE);
        keyAdapter.notifyDataSetChanged();
    }

    private final class KeyAdapter extends BaseAdapter {
        @Override
        public int getCount() {
            return shownKeys.size();
        }

        @Override
        public Object getItem(int position) {
            return shownKeys.get(position);
        }

        @Override
        public long getItemId(int position) {
            return position;
        }

        @Override
        public View getView(int position, View reused, ViewGroup parent) {
            LinearLayout row = (LinearLayout) reused;
            if (row == null) {
                row = vertical();
                row.setPadding(dp(14), dp(10), dp(14), dp(10));
                TextView name = text("", 16, Color.WHITE);
                name.setTypeface(null, Typeface.BOLD);
                row.addView(name);
                row.addView(text("", 13, MUTED));
            }
            KeyEntry entry = shownKeys.get(position);
            String wanted = query(keySearch);
            boolean open = openKeys.contains(entry.id) || (!wanted.isEmpty() && contains(entry.detail, wanted));
            TextView name = (TextView) row.getChildAt(0);
            TextView detail = (TextView) row.getChildAt(1);
            name.setText(entry.name);
            String summary = entry.count == 1 ? "1 keybind" : entry.count + " keybinds";
            detail.setText(open || entry.count == 0 ? entry.detail : summary + ". Tap to show.");
            detail.setTextColor(open ? Color.WHITE : MUTED);
            row.setBackground(pressable(PANEL, dp(14)));
            row.setOnClickListener(v -> {
                if (!openKeys.remove(entry.id)) openKeys.add(entry.id);
                notifyDataSetChanged();
            });
            row.setClickable(entry.count > 0);
            return row;
        }
    }

    private String microphoneMod() {
        for (ModInstaller.Info mod : ModInstaller.scan(modsDir(), true)) {
            if (ModInstaller.usesMicrophone(mod.folder)) return mod.name;
        }
        return null;
    }

    private void tint(Switch toggle) {
        int[][] states = {{android.R.attr.state_checked}, {}};
        toggle.setThumbTintList(new ColorStateList(states, new int[]{GOLD, 0xFFD5DAEE}));
        toggle.setTrackTintList(new ColorStateList(states, new int[]{0xFFB8902E, 0xFF6B759F}));
    }

    private void play() {
        if (game == null) return;
        if (!askedMicrophone
                && checkSelfPermission(Manifest.permission.RECORD_AUDIO) != PackageManager.PERMISSION_GRANTED) {
            String mod = microphoneMod();
            if (mod != null) {
                askedMicrophone = true;
                new AlertDialog.Builder(this)
                        .setTitle(mod + " needs your microphone")
                        .setMessage("It is only asked for because this mod is on. Without it, the mod's voice features will not work.")
                        .setNegativeButton("Play without it", (dialog, which) -> play())
                        .setPositiveButton("Allow", (dialog, which) ->
                                requestPermissions(new String[]{Manifest.permission.RECORD_AUDIO}, MICROPHONE))
                        .show();
                return;
            }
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
        worker.execute(() -> SessionLog.catchUp(getApplicationContext()));
        worker.execute(this::backUp);
        showMods();
        showResults();
        long played = getPreferences(MODE_PRIVATE).getLong("played", 0);
        StringBuilder out = new StringBuilder();
        boolean crashed = false;
        ActivityManager manager = getSystemService(ActivityManager.class);
        for (ApplicationExitInfo exit : manager.getHistoricalProcessExitReasons(null, 0, 5)) {
            if (exit.getTimestamp() >= played && played > 0 && exit.getProcessName().endsWith(":game")) {
                crashed = exit.getReason() == ApplicationExitInfo.REASON_CRASH
                        || exit.getReason() == ApplicationExitInfo.REASON_CRASH_NATIVE
                        || exit.getReason() == ApplicationExitInfo.REASON_ANR
                        || exit.getReason() == ApplicationExitInfo.REASON_SIGNALED
                        && (exit.getStatus() == 4 || exit.getStatus() == 6 || exit.getStatus() == 7
                        || exit.getStatus() == 8 || exit.getStatus() == 11);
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
        crashNotice.setVisibility(crashed ? View.VISIBLE : View.GONE);
        if (crashed) crashText.setVisibility(View.VISIBLE);
    }

    private void downloadLog() {
        worker.execute(() -> {
            String message;
            try {
                message = "Saved to Download/StarModding/" + SessionLog.export(getApplicationContext());
            } catch (IOException | RuntimeException e) {
                message = "Download failed: " + e.getMessage();
            }
            String result = message;
            runOnUiThread(() -> Toast.makeText(this, result, Toast.LENGTH_LONG).show());
        });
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
        if (request == PICK_FOLDER) {
            if (result == RESULT_OK && data != null) readFolder(data.getData());
            return;
        }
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

    private File folderStaging() {
        return new File(getCacheDir(), "folder-import");
    }

    private void readFolder(Uri tree) {
        resultText.setVisibility(View.VISIBLE);
        resultText.setText("Reading the folder...");
        worker.execute(() -> {
            List<File> found = new ArrayList<>();
            try {
                ModInstaller.delete(folderStaging());
                findMods(tree, DocumentsContract.getTreeDocumentId(tree), 0, found);
                if (found.isEmpty()) throw new IOException("No folders with a manifest.json in there");
            } catch (Exception e) {
                runOnUiThread(() -> resultText.setText("Could not use that folder: " + e.getMessage()));
                return;
            }
            runOnUiThread(() -> new AlertDialog.Builder(this)
                    .setTitle("Use these " + found.size() + " mods?")
                    .setMessage("They will be turned on and all your other mods turned off.")
                    .setPositiveButton("Use them", (dialog, which) -> useFolder(found))
                    .setNegativeButton("Cancel", (dialog, which) -> resultText.setVisibility(View.GONE))
                    .show());
        });
    }

    private void useFolder(List<File> found) {
        resultText.setText("Copying mods...");
        worker.execute(() -> {
            String message;
            try {
                message = ModInstaller.useOnly(found, modsDir(), disabledDir());
            } catch (Exception e) {
                message = "Failed: " + e.getMessage();
            }
            ModInstaller.delete(folderStaging());
            String shown = message;
            runOnUiThread(() -> {
                resultText.setText(shown);
                showMods();
            });
        });
    }

    private void findMods(Uri tree, String id, int depth, List<File> found) throws IOException {
        List<String[]> children = children(tree, id);
        for (String[] child : children) {
            if (child[1].equalsIgnoreCase("manifest.json")) {
                File target = new File(folderStaging(), String.valueOf(found.size()));
                copyDocuments(tree, id, target);
                found.add(target);
                return;
            }
        }
        if (depth >= 5) return;
        for (String[] child : children) {
            if (child[2] != null && !child[1].startsWith(".")) findMods(tree, child[0], depth + 1, found);
        }
    }

    private void copyDocuments(Uri tree, String id, File target) throws IOException {
        if (!target.isDirectory() && !target.mkdirs()) throw new IOException("Could not create " + target.getName());
        for (String[] child : children(tree, id)) {
            String name = child[1];
            if (name.equals(".") || name.equals("..") || name.contains("/")) continue;
            File file = new File(target, name);
            if (child[2] != null) {
                copyDocuments(tree, child[0], file);
                continue;
            }
            Uri document = DocumentsContract.buildDocumentUriUsingTree(tree, child[0]);
            try (InputStream in = getContentResolver().openInputStream(document)) {
                Files.copy(in, file.toPath(), StandardCopyOption.REPLACE_EXISTING);
            }
        }
    }

    private List<String[]> children(Uri tree, String id) throws IOException {
        Uri list = DocumentsContract.buildChildDocumentsUriUsingTree(tree, id);
        String[] columns = {Document.COLUMN_DOCUMENT_ID, Document.COLUMN_DISPLAY_NAME, Document.COLUMN_MIME_TYPE};
        List<String[]> found = new ArrayList<>();
        try (Cursor cursor = getContentResolver().query(list, columns, null, null, null)) {
            if (cursor == null) throw new IOException("Android did not list the folder");
            while (cursor.moveToNext()) {
                boolean folder = Document.MIME_TYPE_DIR.equals(cursor.getString(2));
                found.add(new String[]{cursor.getString(0), cursor.getString(1), folder ? "folder" : null});
            }
        }
        return found;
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
        allMods.clear();
        allMods.addAll(mods);
        missing.clear();
        Set<String> active = new HashSet<>();
        for (ModInstaller.Info mod : mods) {
            if (mod.enabled && mod.id != null) active.add(mod.id.toLowerCase(Locale.ROOT));
        }
        for (ModInstaller.Info mod : mods) {
            if (!mod.enabled) continue;
            List<String> needed = new ArrayList<>();
            for (String id : mod.requires) {
                if (!active.contains(id.toLowerCase(Locale.ROOT))) needed.add(id);
            }
            if (!needed.isEmpty()) missing.put(mod, needed);
        }

        long enabled = mods.stream().filter(mod -> mod.enabled).count();
        modCount.setText(mods.isEmpty()
                ? "No mods yet. Tap to add some."
                : enabled + " of " + mods.size() + " mods on. Tap to manage.");
        modProblem.setText(missing.size() == 1
                ? "\u26A0 1 mod is missing something it needs"
                : "\u26A0 " + missing.size() + " mods are missing something they need");
        modProblem.setVisibility(missing.isEmpty() ? View.GONE : View.VISIBLE);
        applyModFilter();
        showKeybinds();
    }

    private void setFilter(int choice) {
        filter = choice;
        applyModFilter();
    }

    private boolean passes(ModInstaller.Info mod, int choice) {
        if (choice == ON) return mod.enabled;
        if (choice == OFF) return !mod.enabled;
        if (choice == NEEDS) return missing.containsKey(mod);
        return true;
    }

    private void applyModFilter() {
        String wanted = query(modSearch);
        shownMods.clear();
        for (ModInstaller.Info mod : allMods) {
            if (passes(mod, filter)
                    && (contains(mod.name, wanted) || contains(mod.author, wanted) || contains(mod.id, wanted))) {
                shownMods.add(mod);
            }
        }
        String[] names = {"All", "On", "Off", "Missing needs"};
        for (int i = 0; i < chips.length; i++) {
            int choice = i;
            long count = allMods.stream().filter(mod -> passes(mod, choice)).count();
            chips[i].setText(names[i] + "  " + count);
            chips[i].setSelected(i == filter);
            chips[i].setTextColor(i == filter ? NIGHT : MUTED);
            chips[i].setBackground(rounded(i == filter ? GOLD : PANEL, dp(20)));
        }
        modEmpty.setText(allMods.isEmpty()
                ? "No mods yet. Tap Add mods and pick one or more .zip files."
                : "No mods match.");
        modEmpty.setVisibility(shownMods.isEmpty() ? View.VISIBLE : View.GONE);
        modAdapter.notifyDataSetChanged();
    }

    private final class ModAdapter extends BaseAdapter {
        @Override
        public int getCount() {
            return shownMods.size();
        }

        @Override
        public Object getItem(int position) {
            return shownMods.get(position);
        }

        @Override
        public long getItemId(int position) {
            return position;
        }

        @Override
        public View getView(int position, View reused, ViewGroup parent) {
            View view = reused == null ? newModRow() : reused;
            ModRow row = (ModRow) view.getTag();
            ModInstaller.Info mod = shownMods.get(position);

            String initial = mod.name.replaceAll("^\\s*(\\[[^\\]]*\\]\\s*)?", "");
            if (initial.isEmpty()) initial = mod.name;
            row.tile.setText(initial.substring(0, initial.offsetByCodePoints(0, 1)).toUpperCase(Locale.ROOT));
            row.tile.setBackground(rounded(mod.enabled
                    ? TILES[Math.floorMod(mod.name.hashCode(), TILES.length)] : RAISED, dp(12)));

            row.name.setText(mod.name);
            row.name.setTextColor(mod.enabled ? Color.WHITE : MUTED);
            boolean problem = missing.containsKey(mod);
            String author = mod.author == null ? "" : "by " + mod.author;
            row.detail.setText(problem ? "\u26A0 Needs " + String.join(", ", missing.get(mod)) : author);
            row.detail.setTextColor(problem ? GOLD : MUTED);

            row.toggle.setOnCheckedChangeListener(null);
            row.toggle.setChecked(mod.enabled);
            row.toggle.jumpDrawablesToCurrentState();
            row.toggle.setContentDescription("Enable " + mod.name);
            row.toggle.setOnCheckedChangeListener((button, checked) -> setEnabled(mod, checked));

            view.setOnClickListener(v -> showDetails(mod));
            return view;
        }

        private View newModRow() {
            LinearLayout view = new LinearLayout(MainActivity.this);
            view.setGravity(Gravity.CENTER_VERTICAL);
            view.setPadding(dp(10), dp(8), dp(6), dp(8));
            view.setBackground(pressable(PANEL, dp(14)));

            ModRow row = new ModRow();
            row.tile = text("", 18, Color.WHITE);
            row.tile.setGravity(Gravity.CENTER);
            row.tile.setTypeface(null, Typeface.BOLD);
            row.tile.setPadding(0, 0, 0, 0);
            view.addView(row.tile, new LinearLayout.LayoutParams(dp(42), dp(42)));

            LinearLayout labels = vertical();
            labels.setPadding(dp(12), 0, dp(8), 0);
            row.name = text("", 15, Color.WHITE);
            row.name.setSingleLine(true);
            row.name.setEllipsize(TextUtils.TruncateAt.END);
            row.name.setPadding(0, 0, 0, 0);
            row.detail = text("", 12, MUTED);
            row.detail.setSingleLine(true);
            row.detail.setEllipsize(TextUtils.TruncateAt.END);
            row.detail.setPadding(0, 0, 0, 0);
            labels.addView(row.name);
            labels.addView(row.detail);
            view.addView(labels, new LinearLayout.LayoutParams(0, -2, 1));

            row.toggle = new Switch(MainActivity.this);
            row.toggle.setMinimumHeight(dp(48));
            row.toggle.setFocusable(false);
            tint(row.toggle);
            view.addView(row.toggle);

            view.setTag(row);
            return view;
        }
    }

    private void showDetails(ModInstaller.Info mod) {
        StringBuilder detail = new StringBuilder();
        if (mod.version != null) detail.append("Version ").append(mod.version).append('\n');
        if (mod.author != null) detail.append("By ").append(mod.author).append('\n');
        if (mod.id != null) detail.append("ID ").append(mod.id).append('\n');
        if (!mod.requires.isEmpty()) detail.append("\nNeeds:\n").append(String.join("\n", mod.requires)).append('\n');
        if (missing.containsKey(mod)) {
            detail.append("\nNot enabled or not installed:\n").append(String.join("\n", missing.get(mod)));
        }
        new AlertDialog.Builder(this)
                .setTitle(mod.name)
                .setMessage(detail.toString().trim())
                .setPositiveButton("Close", null)
                .setNeutralButton("Remove", (dialog, which) -> confirmRemove(mod))
                .show();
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
