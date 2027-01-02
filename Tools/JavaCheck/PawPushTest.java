import android.app.Notification;
import android.app.Service;
import android.os.Build;
import com.google.android.gms.common.GoogleApiAvailabilityLight;
import com.google.firebase.FirebaseApp;
import com.google.firebase.messaging.FirebaseMessaging;
import com.google.firebase.messaging.RemoteMessage;
import com.tiedee.pawai.PawPush;
import java.util.HashMap;
import java.util.Map;

/** Runs the real PawPush.java on a fake phone. */
public class PawPushTest {
    static int checks;

    static void ok(boolean good, String what) {
        checks++;
        if (!good) throw new AssertionError(what);
    }

    static RemoteMessage visit(long leftMs, String body) {
        Map<String, String> d = new HashMap<>();
        d.put("t", "visit");
        d.put("title", "Co ban xin qua choi");
        d.put("body", body);
        d.put("until", Long.toString(System.currentTimeMillis() + leftMs));
        return new RemoteMessage(d);
    }

    public static void main(String[] a) {
        PawPush phone = new PawPush();
        Map<String, Notification> shade = Service.SHADE.shown;

        // phone started only the service, the game never ran: still shows
        phone.onCreate();
        ok(FirebaseApp.APPS.isEmpty(), "no codes yet, no Firebase");
        phone.onMessageReceived(visit(14 * 60000, "A"));
        Notification n = shade.get("visit1");
        ok(n != null && n.text.equals("A") && n.big.equals("A"), "shown");
        ok(n.timeout > 13 * 60000 && n.timeout <= 14 * 60000, "goes away when the request ends");
        ok(n.icon == 42 && n.autoCancel && n.open != null && (n.open.flags & android.app.PendingIntent.FLAG_IMMUTABLE) != 0, "icon, tap opens the game");
        ok(n.channel.equals("pawai_friends") && Service.SHADE.channels.containsKey("pawai_friends"), "own channel");
        phone.onMessageReceived(visit(10 * 60000, "B"));
        ok(shade.size() == 1 && shade.get("visit1").text.equals("B"), "newer replaces older");

        // too late, broken, or not ours: nothing
        shade.clear();
        phone.onMessageReceived(visit(-1000, "late"));
        phone.onMessageReceived(visit(2000, "almost over"));
        Map<String, String> d = new HashMap<>();
        phone.onMessageReceived(new RemoteMessage(d));
        d.put("t", "visit");
        phone.onMessageReceived(new RemoteMessage(d));
        d.put("until", "abc");
        phone.onMessageReceived(new RemoteMessage(d));
        d.put("until", Long.toString(System.currentTimeMillis() + 60000));
        phone.onMessageReceived(new RemoteMessage(d));
        d.put("t", "ad");
        d.put("title", "x");
        d.put("body", "y");
        phone.onMessageReceived(new RemoteMessage(d));
        ok(shade.isEmpty(), "silent");

        // game on screen: silent, and a shown one goes away
        phone.onMessageReceived(visit(60000, "C"));
        PawPush.setPlaying(phone, true);
        ok(shade.isEmpty(), "opening the game clears it");
        phone.onMessageReceived(visit(60000, "D"));
        ok(shade.isEmpty(), "silent while playing");
        PawPush.setPlaying(phone, false);
        phone.onMessageReceived(visit(60000, "E"));
        ok(shade.size() == 1, "hidden again: shows");

        // address
        ok(PawPush.usable(phone), "Play services");
        GoogleApiAvailabilityLight.answer = 1;
        ok(!PawPush.usable(phone), "no Play services");
        ok(PawPush.address().equals(""), "nothing asked yet");
        FirebaseMessaging.hold = true;
        PawPush.ask(phone, "p", "app-1", "key", "1", "Ban be", "note");
        ok(PawPush.address().equals("?"), "asking");
        FirebaseMessaging.later.run();
        ok(PawPush.address().equals("token-1"), "got it");
        ok(Service.SHADE.channels.get("pawai_friends").name.equals("Ban be"), "channel name for the phone's settings");
        FirebaseMessaging.hold = false;
        FirebaseMessaging.next = null;
        PawPush.ask(phone, "p", "app-1", "key", "1", "Ban be", "note");
        ok(PawPush.address().equals(""), "no network");
        FirebaseMessaging.next = "token-2";
        PawPush.ask(phone, "p2", "app-2", "key", "2", "Ban be", "note");
        ok(FirebaseApp.APPS.size() == 1 && FirebaseApp.APPS.get(0).options.getApplicationId().equals("app-2"), "server moved to another Firebase project");
        ok(PawPush.address().equals("token-2"), "address in the new project");
        PawPush.ask(phone, null, "", "", null, "Ban be", "note");
        ok(PawPush.address().equals(""), "bad codes do not crash the game");
        PawPush.ask(phone, "p2", "app-2", "key", "2", "Ban be", "note");

        // service alone again, codes saved from last time
        FirebaseApp.APPS.clear();
        new PawPush().onCreate();
        ok(FirebaseApp.APPS.size() == 1, "codes remembered");

        // Android 7.1
        Build.VERSION.SDK_INT = 25;
        Service.SHADE.channels.clear();
        phone.onMessageReceived(visit(60000, "F"));
        n = shade.get("visit1");
        ok(n.text.equals("F") && n.channel == null && n.timeout == 0 && n.priority == Notification.PRIORITY_HIGH && Service.SHADE.channels.isEmpty(), "old phones");
        System.out.println("JAVA_OK " + checks);
    }
}
