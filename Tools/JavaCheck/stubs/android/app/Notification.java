package android.app;

import android.content.Context;

public class Notification {
    public static final int PRIORITY_HIGH = 1, DEFAULT_SOUND = 1;
    public static final String CATEGORY_SOCIAL = "social";
    public String channel, title, text, big; public int icon, priority; public long timeout; public PendingIntent open; public boolean autoCancel;

    public static abstract class Style { }
    public static class BigTextStyle extends Style { CharSequence s; public BigTextStyle bigText(CharSequence t) { s = t; return this; } }

    public static class Builder {
        private final Notification n = new Notification();
        public Builder(Context c) { }
        public Builder(Context c, String channel) { n.channel = channel; }
        public Builder setTimeoutAfter(long ms) { n.timeout = ms; return this; }
        public Builder setPriority(int p) { n.priority = p; return this; }
        public Builder setDefaults(int d) { return this; }
        public Builder setSmallIcon(int i) { n.icon = i; return this; }
        public Builder setContentTitle(CharSequence t) { n.title = t.toString(); return this; }
        public Builder setContentText(CharSequence t) { n.text = t.toString(); return this; }
        public Builder setStyle(Style s) { n.big = ((BigTextStyle) s).s.toString(); return this; }
        public Builder setCategory(String c) { return this; }
        public Builder setShowWhen(boolean b) { return this; }
        public Builder setAutoCancel(boolean b) { n.autoCancel = b; return this; }
        public Builder setContentIntent(PendingIntent p) { n.open = p; return this; }
        public Notification build() { return n; }
    }
}
