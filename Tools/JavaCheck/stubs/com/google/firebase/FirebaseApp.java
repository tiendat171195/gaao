package com.google.firebase;

import android.content.Context;
import java.util.ArrayList;
import java.util.List;

public class FirebaseApp {
    public static final String DEFAULT_APP_NAME = "[DEFAULT]";
    public static final List<FirebaseApp> APPS = new ArrayList<>();
    public final FirebaseOptions options;
    private FirebaseApp(FirebaseOptions o) { options = o; }
    public static List<FirebaseApp> getApps(Context c) { return new ArrayList<>(APPS); }
    public static FirebaseApp initializeApp(Context c, FirebaseOptions o) {
        if (!APPS.isEmpty()) throw new IllegalStateException("FirebaseApp name [DEFAULT] already exists!");
        FirebaseApp a = new FirebaseApp(o);
        APPS.add(a);
        return a;
    }
    public String getName() { return DEFAULT_APP_NAME; }
    public FirebaseOptions getOptions() { return options; }
    public void delete() { APPS.remove(this); }
}
