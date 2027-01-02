package android.app;

import android.content.Context;
import android.content.SharedPreferences;
import android.content.Intent;
import android.content.pm.ApplicationInfo;
import android.content.pm.PackageManager;
import android.content.res.Resources;
import java.util.HashMap;
import java.util.Map;

/** Fake phone: one set of preferences and one notification manager for the whole test. */
public class Service extends Context {
    public static final Map<String, String> SAVED = new HashMap<>();
    public static final NotificationManager SHADE = new NotificationManager();

    public void onCreate() { }
    public Context getApplicationContext() { return this; }
    public Object getSystemService(String name) { return SHADE; }
    public Resources getResources() { return new Resources(); }
    public String getPackageName() { return "com.tiedee.pawai"; }
    public ApplicationInfo getApplicationInfo() { return new ApplicationInfo(); }
    public PackageManager getPackageManager() { return new PackageManager() { public Intent getLaunchIntentForPackage(String n) { return new Intent(); } }; }
    public SharedPreferences getSharedPreferences(String name, int mode) {
        return new SharedPreferences() {
            public String getString(String k, String d) { return SAVED.getOrDefault(k, d); }
            public Editor edit() {
                return new Editor() {
                    public Editor putString(String k, String v) { SAVED.put(k, v); return this; }
                    public void apply() { }
                };
            }
        };
    }
}
