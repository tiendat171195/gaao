package com.tiedee.pawai;

import android.app.Activity;
import android.content.ContentUris;
import android.database.ContentObserver;
import android.database.Cursor;
import android.net.Uri;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.provider.MediaStore;

/**
 * Tells the game that the player just took a screenshot (called from ScreenshotSignal.cs). Android never hands over the picture, only the event; the game grabs its own frame.
 *  - Android 14+ (API 34): Activity.ScreenCaptureCallback, install-time permission DETECT_SCREEN_CAPTURE (no prompt). Certain.
 *  - Android 13 and lower: no API. Listens for new images in MediaStore. The game does not ask to read photos, so it cannot tell a screenshot from another new image: reported as "maybe" and the game asks.
 * Comments are ASCII on purpose: some JDK setups reject other characters.
 */
public final class PawScreenshots {
    private static Object callback;   // Activity.ScreenCaptureCallback; typed Object so older phones never load that class
    private static ContentObserver observer;
    private static Activity watched;
    private static long lastId = -1, lastAt;

    private PawScreenshots() { }

    /** exact = surely a screenshot; maybe = some new image appeared. Both run on Android's UI thread. Safe to call again. */
    public static synchronized void start(final Activity activity, final Runnable exact, final Runnable maybe) {
        stop();
        watched = activity;
        if (Build.VERSION.SDK_INT >= 34) {
            callback = Api34.register(activity, exact);
            return;
        }
        observer = new ContentObserver(new Handler(Looper.getMainLooper())) {
            @Override
            public void onChange(boolean selfChange, Uri uri) {
                if (isNewForeignImage(activity, uri)) maybe.run();
            }
        };
        activity.getContentResolver().registerContentObserver(MediaStore.Images.Media.EXTERNAL_CONTENT_URI, true, observer);
    }

    public static synchronized void stop() {
        if (watched == null) return;
        if (callback != null) Api34.unregister(watched, callback);
        if (observer != null) watched.getContentResolver().unregisterContentObserver(observer);
        callback = null;
        observer = null;
        watched = null;
    }

    /** A new image that the game did not save itself. The system reports each image several times (row created, file written), so only the first counts, at most one per 1.5 s. */
    private static boolean isNewForeignImage(Activity activity, Uri uri) {
        long id;
        try {
            id = uri == null ? -1 : ContentUris.parseId(uri);
        } catch (RuntimeException e) {   // address of the whole collection, not one image
            return false;
        }
        if (id < 0 || id <= lastId) return false;
        lastId = id;
        if (Build.VERSION.SDK_INT >= 29) {   // without a read permission only our own images are visible (walk photos saved to the gallery): visible = ours
            if (read(activity, uri, MediaStore.MediaColumns._ID) != null) return false;
        } else {   // Android 9 and lower: with the storage permission the path is readable; without it, treat as foreign
            String file = read(activity, uri, MediaStore.MediaColumns.DATA);
            if (file != null && !file.toLowerCase(java.util.Locale.ROOT).contains("screenshot")) return false;
        }
        long now = SystemClock.elapsedRealtime();
        if (now - lastAt < 1500) return false;
        lastAt = now;
        return true;
    }

    /** One column of the image; null = not visible or not allowed. */
    private static String read(Activity activity, Uri uri, String column) {
        try (Cursor c = activity.getContentResolver().query(uri, new String[] { column }, null, null, null)) {
            return c != null && c.moveToFirst() ? c.getString(0) : null;
        } catch (RuntimeException e) {
            return null;
        }
    }

    /** Separate class: never loaded below Android 14. */
    private static final class Api34 {
        static Object register(Activity activity, final Runnable exact) {
            Activity.ScreenCaptureCallback c = new Activity.ScreenCaptureCallback() {
                @Override
                public void onScreenCaptured() {
                    exact.run();
                }
            };
            activity.registerScreenCaptureCallback(activity.getMainExecutor(), c);
            return c;
        }

        static void unregister(Activity activity, Object c) {
            activity.unregisterScreenCaptureCallback((Activity.ScreenCaptureCallback) c);
        }
    }
}
