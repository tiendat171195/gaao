package com.google.firebase.messaging;

import com.google.android.gms.tasks.OnCompleteListener;
import com.google.android.gms.tasks.Task;

public class FirebaseMessaging {
    public static String next = "token-1"; public static boolean hold; public static Runnable later;
    public static FirebaseMessaging getInstance() {
        if (com.google.firebase.FirebaseApp.APPS.isEmpty()) throw new IllegalStateException("Default FirebaseApp is not initialized");
        return new FirebaseMessaging();
    }
    public Task<String> getToken() {
        final String t = next;
        return new Task<String>() {
            public boolean isSuccessful() { return t != null; }
            public String getResult() { if (t == null) throw new RuntimeException("SERVICE_NOT_AVAILABLE"); return t; }
            public Task<String> addOnCompleteListener(OnCompleteListener<String> l) { Runnable r = () -> l.onComplete(this); if (hold) later = r; else r.run(); return this; }
        };
    }
}
