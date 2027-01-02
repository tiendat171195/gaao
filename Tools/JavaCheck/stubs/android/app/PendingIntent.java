package android.app;

import android.content.Context;
import android.content.Intent;

public class PendingIntent {
    public static final int FLAG_UPDATE_CURRENT = 1 << 27, FLAG_IMMUTABLE = 1 << 26;
    public int flags;
    public static PendingIntent getActivity(Context c, int code, Intent i, int flags) { PendingIntent p = new PendingIntent(); p.flags = flags; return p; }
}
