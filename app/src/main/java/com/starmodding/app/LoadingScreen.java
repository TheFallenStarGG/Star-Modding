package com.starmodding.app;

import android.app.Activity;
import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.Color;
import android.graphics.PixelFormat;
import android.graphics.Typeface;
import android.os.Build;
import android.os.Handler;
import android.os.HandlerThread;
import android.os.SystemClock;
import android.text.TextUtils;
import android.view.Gravity;
import android.view.View;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.view.WindowManager;
import android.window.OnBackInvokedDispatcher;
import android.widget.LinearLayout;
import android.widget.ProgressBar;
import android.widget.TextView;

import java.io.File;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;

// A window with its own thread, so it keeps drawing and taking touches while the game's thread is busy.
final class LoadingScreen {
    private static final int GOLD = 0xFFFFD35A;
    private static final int NIGHT = 0xFF141833;
    private static final int MUTED = 0xFFAAB2D5;
    private static final long GIVE_UP_MS = 180_000;

    static File statusFile(Context context) {
        return new File(context.getCodeCacheDir(), "loading.txt");
    }

    // tells the loader that input has moved over here and it can start on the mods
    static File readyFile(Context context) {
        return new File(context.getCodeCacheDir(), "screen-ready.txt");
    }

    private final Activity activity;
    private final HandlerThread thread = new HandlerThread("loading-screen");
    private Handler handler;
    private View root;
    private TextView step, detail, time;
    private ProgressBar bar;
    private long started, changed;
    private String last = "";

    private LoadingScreen(Activity activity) {
        this.activity = activity;
    }

    // returns null when the loader never started, so there is nothing to wait for
    static LoadingScreen show(Activity activity) {
        if (!statusFile(activity.getApplication()).isFile()) return null;
        LoadingScreen screen = new LoadingScreen(activity);
        View decor = activity.getWindow().getDecorView();
        if (decor.isAttachedToWindow()) {
            screen.start(decor);
        } else {
            decor.addOnAttachStateChangeListener(new View.OnAttachStateChangeListener() {
                @Override
                public void onViewAttachedToWindow(View view) {
                    view.removeOnAttachStateChangeListener(this);
                    screen.start(view);
                }

                @Override
                public void onViewDetachedFromWindow(View view) {
                }
            });
        }
        return screen;
    }

    private void start(View decor) {
        WindowManager.LayoutParams params = new WindowManager.LayoutParams(-1, -1,
                WindowManager.LayoutParams.TYPE_APPLICATION_PANEL,
                // focusable, so Back and other keys come here and never wait on the game's thread
                WindowManager.LayoutParams.FLAG_LAYOUT_IN_SCREEN
                        | WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON
                        | WindowManager.LayoutParams.FLAG_HARDWARE_ACCELERATED,
                PixelFormat.OPAQUE);
        params.token = decor.getWindowToken();
        params.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES;
        WindowManager windows = activity.getWindowManager();
        thread.start();
        handler = new Handler(thread.getLooper());
        handler.post(() -> {
            root = build();
            root.setFocusableInTouchMode(true);
            root.setOnKeyListener((view, code, event) -> true);
            root.getViewTreeObserver().addOnWindowFocusChangeListener(focused -> {
                if (focused) ready();
            });
            windows.addView(root, params);
            root.requestFocus();
            if (Build.VERSION.SDK_INT >= 33) {
                OnBackInvokedDispatcher back = root.findOnBackInvokedDispatcher();
                if (back != null) {
                    back.registerOnBackInvokedCallback(OnBackInvokedDispatcher.PRIORITY_DEFAULT, () -> {
                    });
                }
            }
            WindowInsetsController bars = root.getWindowInsetsController();
            if (bars != null) bars.hide(WindowInsets.Type.systemBars());
            started = changed = SystemClock.elapsedRealtime();
            refresh();
        });
    }

    private void ready() {
        try {
            Files.write(readyFile(activity.getApplication()).toPath(), new byte[0]);
        } catch (IOException ignored) {
            // the loader stops waiting after a few seconds
        }
    }

    void close() {
        if (handler != null) handler.post(this::remove);
    }

    private void remove() {
        handler.removeCallbacksAndMessages(null);
        if (root != null) {
            try {
                activity.getWindowManager().removeViewImmediate(root);
            } catch (IllegalArgumentException ignored) {
            }
            root = null;
        }
        thread.quitSafely();
    }

    private void refresh() {
        Context app = activity.getApplication();
        long now = SystemClock.elapsedRealtime();
        String status = read(statusFile(app));
        if (status.equals("done")) {
            remove();
            return;
        }
        // status is "done count|total|what is happening"
        String[] parts = status.split("\\|", 3);
        if (parts.length == 3 && !status.equals(last)) {
            last = status;
            changed = now;
            step.setText(parts[2]);
            try {
                int total = Integer.parseInt(parts[1]);
                bar.setIndeterminate(total == 0);
                if (total > 0) {
                    bar.setMax(total);
                    bar.setProgress(Integer.parseInt(parts[0]));
                }
            } catch (NumberFormatException ignored) {
            }
        }
        String log = read(ModHost.modsFile(app));
        detail.setText(log.substring(log.lastIndexOf('\n') + 1).trim());
        time.setText((now - started) / 1000 + " s");
        if (now - changed > GIVE_UP_MS) {
            remove();
            return;
        }
        handler.postDelayed(this::refresh, 250);
    }

    private static String read(File file) {
        try {
            return new String(Files.readAllBytes(file.toPath()), StandardCharsets.UTF_8).trim();
        } catch (IOException e) {
            return "";
        }
    }

    private View build() {
        float density = activity.getResources().getDisplayMetrics().density;
        LinearLayout column = new LinearLayout(activity);
        column.setOrientation(LinearLayout.VERTICAL);
        column.setGravity(Gravity.CENTER);
        column.setBackgroundColor(NIGHT);
        int side = (int) (64 * density);
        column.setPadding(side, 0, side, 0);

        TextView title = text("Star Modding", 30, GOLD);
        title.setTypeface(null, Typeface.BOLD);
        column.addView(title);

        bar = new ProgressBar(activity, null, android.R.attr.progressBarStyleHorizontal);
        bar.setIndeterminate(true);
        bar.setProgressTintList(ColorStateList.valueOf(GOLD));
        bar.setIndeterminateTintList(ColorStateList.valueOf(GOLD));
        column.addView(bar, new LinearLayout.LayoutParams(-1, (int) (24 * density)));

        step = text("Starting the game", 18, Color.WHITE);
        column.addView(step);
        detail = text("", 12, MUTED);
        column.addView(detail);
        time = text("", 12, MUTED);
        column.addView(time);
        return column;
    }

    private TextView text(String value, int size, int color) {
        TextView view = new TextView(activity);
        view.setText(value);
        view.setTextSize(size);
        view.setTextColor(color);
        view.setGravity(Gravity.CENTER);
        view.setSingleLine(true);
        view.setEllipsize(TextUtils.TruncateAt.END);
        return view;
    }
}
