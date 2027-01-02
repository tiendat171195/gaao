package com.tiedee.pawai;

import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.os.Build;

import com.google.android.gms.common.GoogleApiAvailabilityLight;
import com.google.android.gms.tasks.OnCompleteListener;
import com.google.android.gms.tasks.Task;
import com.google.firebase.FirebaseApp;
import com.google.firebase.FirebaseOptions;
import com.google.firebase.messaging.FirebaseMessaging;
import com.google.firebase.messaging.FirebaseMessagingService;
import com.google.firebase.messaging.RemoteMessage;

import java.util.Map;

/**
 * Wakes up when the PawAI server says that a friend asks to visit while the game is closed (GDD G117). Called from MobilePushTokens.cs; messages come from Server/PawAI.Server/Push.cs.
 *  - The server sends data only (t, title, body, until), so this class decides what shows: nothing once the request has ended, nothing while the game is on screen,
 *    and the notification removes itself when the request ends (Android 8+; older phones still show the end time in the text).
 *  - Firebase gets its app codes from the PawAI server, not from google-services.json, so none of them is in the build or in git.
 * This file sits in a folder that Unity ignores ("~"). PushGradle.cs copies it into the Gradle project together with the firebase-messaging library.
 * Comments are ASCII on purpose: some JDK setups reject other characters.
 */
public final class PawPush extends FirebaseMessagingService {
    private static final String CHANNEL = "pawai_friends", TAG = "visit", PREFS = "pawai_push";
    private static final int ID = 1;
    private static final long SHORTEST_MS = 5000L;

    private static volatile boolean playing;
    private static volatile String result = "";   // "?" = still asking, "" = failed, else the address

    // ---- called by the game

    /** Google Play services present and usable (phones without them never get an address). */
    public static boolean usable(Context context) {
        return GoogleApiAvailabilityLight.getInstance().isGooglePlayServicesAvailable(context) == 0;
    }

    /** Starts asking Google for this phone's address; poll address() for the answer. */
    public static void ask(Context context, String projectId, String appId, String apiKey, String senderId, String channelName, String channelNote) {
        result = "?";
        try {
            Context app = context.getApplicationContext();
            app.getSharedPreferences(PREFS, MODE_PRIVATE).edit().putString("project", projectId).putString("app", appId).putString("key", apiKey).putString("sender", senderId)
                .putString("channel", channelName).putString("note", channelNote).apply();
            firebase(app);
            channel(app);
            FirebaseMessaging.getInstance().getToken().addOnCompleteListener(new OnCompleteListener<String>() {
                @Override
                public void onComplete(Task<String> task) {
                    String token = task.isSuccessful() ? task.getResult() : null;
                    result = token == null ? "" : token;
                }
            });
        } catch (RuntimeException e) {
            result = "";
        }
    }

    public static String address() {
        return result;
    }

    /** The game is on screen: its own mailbox tells the player, so messages stay silent and a shown one goes away. */
    public static void setPlaying(Context context, boolean on) {
        playing = on;
        if (on) ((NotificationManager) context.getSystemService(Context.NOTIFICATION_SERVICE)).cancel(TAG, ID);
    }

    // ---- called by Google

    @Override
    public void onCreate() {
        super.onCreate();
        try {
            firebase(this);   // the phone may start only this service, without the game
        } catch (RuntimeException e) {
            // no codes saved yet: showing a message does not need them
        }
    }

    @Override
    public void onMessageReceived(RemoteMessage message) {
        Map<String, String> data = message.getData();
        if (playing || !TAG.equals(data.get("t"))) return;
        long until;
        try {
            until = Long.parseLong(data.get("until"));
        } catch (NumberFormatException e) {
            return;
        }
        long left = until - System.currentTimeMillis();
        String title = data.get("title"), body = data.get("body");
        if (left < SHORTEST_MS || title == null || body == null) return;   // arrived late: the request is over
        show(title, body, left);
    }

    private void show(String title, String body, long left) {
        NotificationManager manager = channel(this);
        Notification.Builder b;
        if (Build.VERSION.SDK_INT >= 26) {
            b = new Notification.Builder(this, CHANNEL);
            b.setTimeoutAfter(left);
        } else {
            b = new Notification.Builder(this);
            b.setPriority(Notification.PRIORITY_HIGH).setDefaults(Notification.DEFAULT_SOUND);
        }
        int icon = getResources().getIdentifier("pawai_small", "drawable", getPackageName());
        b.setSmallIcon(icon != 0 ? icon : getApplicationInfo().icon).setContentTitle(title).setContentText(body).setStyle(new Notification.BigTextStyle().bigText(body))
            .setCategory(Notification.CATEGORY_SOCIAL).setShowWhen(true).setAutoCancel(true);
        Intent open = getPackageManager().getLaunchIntentForPackage(getPackageName());
        if (open != null) b.setContentIntent(PendingIntent.getActivity(this, 0, open, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE));
        manager.notify(TAG, ID, b.build());   // same tag and id: a newer request replaces the older one
    }

    /** Own channel, so the player can mute visitors in the phone's settings without muting the pet. */
    private static NotificationManager channel(Context context) {
        NotificationManager manager = (NotificationManager) context.getSystemService(Context.NOTIFICATION_SERVICE);
        if (Build.VERSION.SDK_INT >= 26) {
            SharedPreferences p = context.getSharedPreferences(PREFS, MODE_PRIVATE);
            NotificationChannel c = new NotificationChannel(CHANNEL, p.getString("channel", "PawAI"), NotificationManager.IMPORTANCE_HIGH);
            c.setDescription(p.getString("note", ""));
            manager.createNotificationChannel(c);
        }
        return manager;
    }

    private static synchronized void firebase(Context context) {
        SharedPreferences p = context.getSharedPreferences(PREFS, MODE_PRIVATE);
        String app = p.getString("app", null);
        if (app == null) return;
        for (FirebaseApp old : FirebaseApp.getApps(context)) {
            if (!FirebaseApp.DEFAULT_APP_NAME.equals(old.getName())) continue;
            if (app.equals(old.getOptions().getApplicationId())) return;
            old.delete();   // the server moved to another Firebase project
            break;
        }
        FirebaseApp.initializeApp(context, new FirebaseOptions.Builder().setProjectId(p.getString("project", null)).setApplicationId(app).setApiKey(p.getString("key", ""))
            .setGcmSenderId(p.getString("sender", null)).build());
    }
}
