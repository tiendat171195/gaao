package com.google.firebase;

public final class FirebaseOptions {
    private String app; public String project, key, sender;
    public String getApplicationId() { return app; }
    public static final class Builder {
        private final FirebaseOptions o = new FirebaseOptions();
        public Builder setProjectId(String s) { o.project = s; return this; }
        public Builder setApplicationId(String s) { if (s == null || s.isEmpty()) throw new IllegalArgumentException("ApplicationId must be set."); o.app = s; return this; }
        public Builder setApiKey(String s) { if (s == null || s.isEmpty()) throw new IllegalArgumentException("ApiKey must be set."); o.key = s; return this; }
        public Builder setGcmSenderId(String s) { o.sender = s; return this; }
        public FirebaseOptions build() { return o; }
    }
}
