package com.riseon.appupdate;

import android.app.Activity;
import android.content.ActivityNotFoundException;
import android.content.Intent;
import android.net.Uri;

import com.google.android.play.core.appupdate.AppUpdateInfo;
import com.google.android.play.core.appupdate.AppUpdateManager;
import com.google.android.play.core.appupdate.AppUpdateManagerFactory;
import com.google.android.play.core.appupdate.AppUpdateOptions;
import com.google.android.play.core.install.InstallException;
import com.google.android.play.core.install.model.AppUpdateType;
import com.google.android.play.core.install.model.InstallErrorCode;
import com.google.android.play.core.install.model.UpdateAvailability;

/** Google Play's in-app updates for the C# side. The listener comes back on the UI thread, once per call. */
public final class PlayUpdate {
    public interface Listener {
        /**
         * @param error Google Play's own error code, 0 when there is none.
         * @param message What failed; for UPDATE the version code Google Play offers.
         */
        void onDone(int code, int error, String message);
    }

    // The answers of check.
    private static final int UPDATE = 0;
    private static final int NO_UPDATE = 1;
    private static final int NOT_FROM_PLAY = 2;

    // The answers of update.
    private static final int ACCEPTED = 0;
    private static final int CANCELED = 1;

    // The answer of both.
    private static final int FAILED = 3;

    private PlayUpdate() { }

    public static void check(final Activity activity, final Listener listener) {
        run(activity, listener, () -> AppUpdateManagerFactory.create(activity).getAppUpdateInfo()
                .addOnSuccessListener(info -> {
                    if (hasUpdate(info)) listener.onDone(UPDATE, 0, String.valueOf(info.availableVersionCode()));
                    else listener.onDone(NO_UPDATE, 0, null);
                })
                .addOnFailureListener(error -> fail(listener, error)));
    }

    /** Google Play updates over the whole screen and restarts the game, so ACCEPTED is seldom heard. */
    public static void update(final Activity activity, final Listener listener) {
        run(activity, listener, () -> {
            AppUpdateManager manager = AppUpdateManagerFactory.create(activity);
            AppUpdateOptions options = AppUpdateOptions.newBuilder(AppUpdateType.IMMEDIATE).build();
            manager.getAppUpdateInfo()
                    .addOnSuccessListener(info -> {
                        if (!hasUpdate(info) || !info.isUpdateTypeAllowed(options)) {
                            listener.onDone(FAILED, 0, "Google Play offers no update over the game");
                            return;
                        }
                        manager.startUpdateFlow(info, activity, options)
                                .addOnSuccessListener(result -> {
                                    if (result == Activity.RESULT_OK) listener.onDone(ACCEPTED, 0, null);
                                    else if (result == Activity.RESULT_CANCELED) listener.onDone(CANCELED, 0, null);
                                    else listener.onDone(FAILED, result, "Google Play could not start the update");
                                })
                                .addOnFailureListener(error -> fail(listener, error));
                    })
                    .addOnFailureListener(error -> fail(listener, error));
        });
    }

    /** False when nothing on the device opens the page. */
    public static boolean openStorePage(final Activity activity) {
        Uri page = Uri.parse("https://play.google.com/store/apps/details?id=" + activity.getPackageName());
        // Google Play by name, so a phone with several stores or browsers does not ask the player which one to use.
        return open(activity, new Intent(Intent.ACTION_VIEW, page).setPackage("com.android.vending"))
                || open(activity, new Intent(Intent.ACTION_VIEW, page));
    }

    private static boolean open(Activity activity, Intent intent) {
        try {
            activity.startActivity(intent);
            return true;
        } catch (ActivityNotFoundException error) {
            return false;
        }
    }

    // An update the player started earlier and left counts too: starting it again resumes it.
    private static boolean hasUpdate(AppUpdateInfo info) {
        int availability = info.updateAvailability();
        return availability == UpdateAvailability.UPDATE_AVAILABLE
                || availability == UpdateAvailability.DEVELOPER_TRIGGERED_UPDATE_IN_PROGRESS;
    }

    private static void run(Activity activity, Listener listener, Runnable action) {
        activity.runOnUiThread(() -> {
            try {
                action.run();
            } catch (RuntimeException error) {
                fail(listener, error);
            }
        });
    }

    private static void fail(Listener listener, Exception error) {
        int code = error instanceof InstallException ? ((InstallException) error).getErrorCode() : 0;
        boolean notFromPlay = code == InstallErrorCode.ERROR_APP_NOT_OWNED
                || code == InstallErrorCode.ERROR_PLAY_STORE_NOT_FOUND
                || code == InstallErrorCode.ERROR_API_NOT_AVAILABLE;
        listener.onDone(notFromPlay ? NOT_FROM_PLAY : FAILED, code, String.valueOf(error.getMessage()));
    }
}
