package com.google.android.gms.common;

import android.content.Context;

public class GoogleApiAvailabilityLight {
    public static int answer = 0;
    public static GoogleApiAvailabilityLight getInstance() { return new GoogleApiAvailabilityLight(); }
    public int isGooglePlayServicesAvailable(Context c) { return answer; }
}
