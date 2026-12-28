package com.starmodding.app;

import android.app.Activity;
import android.app.AppComponentFactory;
import android.app.Application;
import android.content.Context;
import android.content.ContextWrapper;
import android.content.Intent;
import android.content.pm.ActivityInfo;
import android.content.pm.ApplicationInfo;
import android.content.pm.PackageManager;
import android.content.res.loader.ResourcesLoader;
import android.content.res.loader.ResourcesProvider;
import android.os.Bundle;
import android.os.ParcelFileDescriptor;
import android.util.Log;

import java.io.File;
import java.io.IOException;
import java.lang.reflect.Field;
import java.lang.reflect.Method;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.ArrayList;
import java.util.List;

public class GameLauncher extends AppComponentFactory {
    static final String ACTIVITY = "com.starmodding.app.GameActivity";

    private Application application;

    @Override
    public Application instantiateApplication(ClassLoader loader, String name)
            throws InstantiationException, IllegalAccessException, ClassNotFoundException {
        application = super.instantiateApplication(loader, name);
        return application;
    }

    @Override
    public Activity instantiateActivity(ClassLoader loader, String name, Intent intent)
            throws InstantiationException, IllegalAccessException, ClassNotFoundException {
        if (!ACTIVITY.equals(name)) return super.instantiateActivity(loader, name, intent);
        SessionLog.start(application);
        catchCrashes(application);
        try {
            return load(intent.getStringExtra("game"));
        } catch (Throwable e) {
            record(application, e);
            throw new RuntimeException(e);
        }
    }

    private Activity load(String game) throws Exception {
        PackageManager pm = application.getPackageManager();
        Context other = application.createPackageContext(game,
                Context.CONTEXT_INCLUDE_CODE | Context.CONTEXT_IGNORE_SECURITY);
        ClassLoader code = other.getClassLoader();
        ApplicationInfo info = pm.getApplicationInfo(game, 0);
        String main = pm.getLaunchIntentForPackage(game).getComponent().getClassName();
        ActivityInfo activity = pm.getActivityInfo(pm.getLaunchIntentForPackage(game).getComponent(), 0);

        List<String> apks = new ArrayList<>();
        apks.add(info.sourceDir);
        if (info.splitSourceDirs != null) {
            for (String split : info.splitSourceDirs) apks.add(split);
        }

        ResourcesLoader resources = new ResourcesLoader();
        for (String apk : apks) {
            try (ParcelFileDescriptor file = ParcelFileDescriptor.open(new File(apk), ParcelFileDescriptor.MODE_READ_ONLY)) {
                resources.addProvider(ResourcesProvider.loadFromApk(file));
            }
        }
        application.getResources().addLoaders(resources);

        application.registerActivityLifecycleCallbacks(new Application.ActivityLifecycleCallbacks() {
            @Override
            public void onActivityPreCreated(Activity created, Bundle state) {
                created.getResources().addLoaders(resources);
                if (activity.getThemeResource() != 0) created.setTheme(activity.getThemeResource());
            }

            @Override
            public void onActivityCreated(Activity a, Bundle b) {
            }

            @Override
            public void onActivityStarted(Activity a) {
            }

            private LoadingScreen loading;
            private boolean shown;

            @Override
            public void onActivityResumed(Activity a) {
                if (shown || !a.getClass().getName().equals(main)) return;
                shown = true;
                loading = LoadingScreen.show(a);
            }

            @Override
            public void onActivityPaused(Activity a) {
            }

            @Override
            public void onActivityStopped(Activity a) {
                Backup.soon(application);
            }

            @Override
            public void onActivitySaveInstanceState(Activity a, Bundle b) {
            }

            @Override
            public void onActivityDestroyed(Activity a) {
                if (loading != null && a.getClass().getName().equals(main)) loading.close();
            }
        });

        Context context = new ContextWrapper(application) {
            @Override
            public ClassLoader getClassLoader() {
                return code;
            }

            @Override
            public ApplicationInfo getApplicationInfo() {
                return info;
            }

            @Override
            public Context getApplicationContext() {
                return this;
            }
        };
        ApplicationInfo patched = new ApplicationInfo(info);
        patched.nativeLibraryDir = RuntimePatcher.build(application, info);
        Context runtime = new ContextWrapper(context) {
            @Override
            public ApplicationInfo getApplicationInfo() {
                return patched;
            }

            @Override
            public Context getApplicationContext() {
                return this;
            }
        };
        startRuntime(code, runtime, patched, apks.toArray(new String[0]));
        setGameContext(code, new ContextWrapper(context) {
            @Override
            public String getPackageName() {
                return game;
            }

            @Override
            public Context getApplicationContext() {
                return this;
            }
        });
        LoadingScreen.statusFile(application).delete();
        LoadingScreen.readyFile(application).delete();
        ModHost.start(application, game);
        Backup.schedule(application);
        return (Activity) code.loadClass(main).newInstance();
    }

    private void startRuntime(ClassLoader code, Context context, ApplicationInfo info, String[] apks) throws Exception {
        Class<?> manager = code.loadClass("mono.MonoPackageManager");
        for (Method method : manager.getDeclaredMethods()) {
            if (!method.getName().equals("LoadApplication")) continue;
            method.setAccessible(true);
            RuntimePatcher.loader = method.toString();
            if (method.getParameterCount() == 1) {
                method.invoke(null, context);
                return;
            }
            if (method.getParameterCount() == 3) {
                method.invoke(null, context, info, apks);
                return;
            }
        }
        throw new IllegalStateException("No known LoadApplication in the game");
    }

    private void setGameContext(ClassLoader code, Context context) throws Exception {
        boolean set = false;
        for (String name : new String[]{"mono.MonoPackageManager", "net.dot.android.ApplicationRegistration"}) {
            try {
                Field field = code.loadClass(name).getDeclaredField("Context");
                field.setAccessible(true);
                field.set(null, context);
                set = true;
            } catch (ClassNotFoundException | NoSuchFieldException ignored) {
            }
        }
        if (!set) throw new IllegalStateException("No application context field in the game");
    }

    static File crashFile(Context context) {
        return new File(context.getCodeCacheDir(), "crash.txt");
    }

    private static void catchCrashes(Context context) {
        Thread.UncaughtExceptionHandler next = Thread.getDefaultUncaughtExceptionHandler();
        Thread.setDefaultUncaughtExceptionHandler((thread, error) -> {
            record(context, error);
            next.uncaughtException(thread, error);
        });
    }

    private static void record(Context context, Throwable error) {
        try {
            Files.write(crashFile(context).toPath(), Log.getStackTraceString(error).getBytes(StandardCharsets.UTF_8));
        } catch (IOException e) {
            Log.e("StarModding", "Could not save crash", e);
        }
    }
}
