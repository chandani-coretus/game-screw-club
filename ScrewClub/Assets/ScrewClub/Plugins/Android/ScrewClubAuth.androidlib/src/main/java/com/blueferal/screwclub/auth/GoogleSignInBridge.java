// Screw Club - "Continue with Google" with Android Credential Manager.
// C# calls signIn(activity, webClientId, callback); the callback runs on a background thread,
// so the C# side queues the result for Unity's main thread.
package com.blueferal.screwclub.auth;

import android.app.Activity;
import android.os.CancellationSignal;

import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;

import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;

import java.util.concurrent.Executors;

public final class GoogleSignInBridge {

    /** Implemented in C# with AndroidJavaProxy. error is "" on success, "cancelled" when the player backed out. */
    public interface Callback {
        void onResult(String idToken, String displayName, String error);
    }

    private GoogleSignInBridge() {}

    public static void signIn(final Activity activity, final String webClientId, final Callback callback) {
        try {
            GetSignInWithGoogleOption option = new GetSignInWithGoogleOption.Builder(webClientId).build();
            GetCredentialRequest request = new GetCredentialRequest.Builder().addCredentialOption(option).build();
            CredentialManager.create(activity).getCredentialAsync(activity, request, new CancellationSignal(),
                Executors.newSingleThreadExecutor(),
                new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                    @Override
                    public void onResult(GetCredentialResponse response) {
                        Credential c = response.getCredential();
                        if (c instanceof CustomCredential
                                && GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(c.getType())) {
                            try {
                                GoogleIdTokenCredential g = GoogleIdTokenCredential.createFrom(c.getData());
                                String name = g.getDisplayName();
                                callback.onResult(g.getIdToken(), name == null ? "" : name, "");
                            } catch (Exception e) {
                                callback.onResult("", "", "bad_credential: " + e.getMessage());
                            }
                        } else {
                            callback.onResult("", "", "unexpected_credential");
                        }
                    }

                    @Override
                    public void onError(GetCredentialException e) {
                        boolean cancelled = e instanceof GetCredentialCancellationException;
                        callback.onResult("", "", cancelled ? "cancelled" : e.getClass().getSimpleName() + ": " + e.getMessage());
                    }
                });
        } catch (Throwable t) {
            callback.onResult("", "", "start_failed: " + t.getMessage());
        }
    }
}
