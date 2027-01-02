package android.app;

import java.util.HashMap;
import java.util.Map;

public class NotificationManager {
    public static final int IMPORTANCE_HIGH = 4;
    public final Map<String, Notification> shown = new HashMap<>();
    public final Map<String, NotificationChannel> channels = new HashMap<>();
    public void notify(String tag, int id, Notification n) { shown.put(tag + id, n); }
    public void cancel(String tag, int id) { shown.remove(tag + id); }
    public void createNotificationChannel(NotificationChannel c) { channels.put(c.id, c); }
}
