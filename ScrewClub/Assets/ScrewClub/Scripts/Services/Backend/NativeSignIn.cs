// Screw Club - "Continue with Google" and "Continue with Apple": gets a token from the phone's own sign-in UI.
//
//   Android Google : Credential Manager (Plugins/Android/ScrewClubAuth.androidlib), ID token for the Web client id.
//   iOS Google     : secure system web window (Plugins/iOS/ScrewClubAuth.mm) + OAuth code flow with PKCE for the
//                    iOS client id; the code is exchanged for an ID token here (iOS clients have no secret).
//   iOS Apple      : AuthenticationServices with SHA-256 of the server's one-time nonce.
//
// The tokens are then sent to the Game Platform (PlatformAccount.SignInGoogle / SignInApple), which checks them.
// Every callback runs on Unity's main thread.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using ScrewClub.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace ScrewClub.Services.Online
{
    /// <summary>Result of a native sign-in. Error is "" on success, "cancelled" when the player backed out.</summary>
    public sealed class NativeToken
    {
        public string IdToken = "", AuthorizationCode = "", DisplayName = "", Error = "";
        public bool Ok { get { return string.IsNullOrEmpty(Error) && !string.IsNullOrEmpty(IdToken); } }
        public bool Cancelled { get { return Error == "cancelled"; } }
        public static NativeToken Fail(string e) { return new NativeToken { Error = e }; }
    }

    public sealed class NativeSignIn : MonoBehaviour
    {
        public const string ReceiverName = "ScrewClubNativeSignIn"; // the native code sends messages to this GameObject
        public static NativeSignIn I { get; private set; }

        public static bool GoogleAvailable
        {
            get
            {
#if UNITY_EDITOR
                return false;
#elif UNITY_ANDROID || UNITY_IOS
                return true;
#else
                return false;
#endif
            }
        }

        public static bool AppleAvailable
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return ScrewClub_AppleAvailable();
#else
                return false;
#endif
            }
        }

        private readonly Queue<Action> _main = new Queue<Action>();
        private Action<NativeToken> _googleDone, _appleDone, _webDone;

        public static NativeSignIn Create(Transform parent)
        {
            if (I != null) return I;
            var go = new GameObject(ReceiverName);
            go.transform.SetParent(parent, false);
            I = go.AddComponent<NativeSignIn>();
            return I;
        }

        private void Update()
        {
            while (true)
            {
                Action a;
                lock (_main) { if (_main.Count == 0) break; a = _main.Dequeue(); }
                try { a(); } catch (Exception e) { Debug.LogException(e); }
            }
        }

        private void Post(Action a) { lock (_main) _main.Enqueue(a); }

        // ------------------------------------------------------------------ Google

        public void Google(Action<NativeToken> done)
        {
            if (_googleDone != null) return; // already showing
            _googleDone = done;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var bridge = new AndroidJavaClass("com.blueferal.screwclub.auth.GoogleSignInBridge"))
                {
                    AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    bridge.CallStatic("signIn", activity, BackendConfig.GoogleWebClientId, new GoogleCallback(this));
                }
            }
            catch (Exception e) { FinishGoogle(NativeToken.Fail("start_failed: " + e.Message)); }
#elif UNITY_IOS && !UNITY_EDITOR
            GoogleIos();
#else
            FinishGoogle(NativeToken.Fail("Google sign-in works on Android and iPhone only."));
#endif
        }

        private void FinishGoogle(NativeToken t)
        {
            Action<NativeToken> d = _googleDone;
            _googleDone = null;
            if (d != null) d(t);
        }

#if UNITY_ANDROID
        private sealed class GoogleCallback : AndroidJavaProxy
        {
            private readonly NativeSignIn _owner;
            public GoogleCallback(NativeSignIn owner) : base("com.blueferal.screwclub.auth.GoogleSignInBridge$Callback") { _owner = owner; }

            // called by Java on a background thread
            public void onResult(string idToken, string displayName, string error)
            {
                var t = new NativeToken { IdToken = idToken ?? "", DisplayName = displayName ?? "", Error = error ?? "" };
                if (!string.IsNullOrEmpty(t.Error) && !t.Cancelled) Debug.Log("Screw Club Google sign-in: " + t.Error);
                _owner.Post(delegate { _owner.FinishGoogle(t); });
            }
        }
#endif

        // iOS: OAuth 2.0 authorization code flow with PKCE in a secure web window, then code -> ID token.
        private string _verifier, _state;

        private void GoogleIos()
        {
            _verifier = RandomUrlSafe(48);
            _state = RandomUrlSafe(16);
            string challenge = Base64Url(Sha256(Encoding.ASCII.GetBytes(_verifier)));
            string url = "https://accounts.google.com/o/oauth2/v2/auth"
                + "?client_id=" + Uri.EscapeDataString(BackendConfig.GoogleIosClientId)
                + "&redirect_uri=" + Uri.EscapeDataString(BackendConfig.GoogleIosRedirect)
                + "&response_type=code&scope=" + Uri.EscapeDataString("openid email profile")
                + "&code_challenge=" + challenge + "&code_challenge_method=S256"
                + "&state=" + _state + "&prompt=select_account";
            _webDone = delegate (NativeToken r)
            {
                if (!string.IsNullOrEmpty(r.Error)) { FinishGoogle(r); return; }
                Dictionary<string, string> q = Query(r.IdToken); // IdToken carries the callback URL here
                string code, state, err;
                q.TryGetValue("code", out code); q.TryGetValue("state", out state); q.TryGetValue("error", out err);
                if (!string.IsNullOrEmpty(err)) { FinishGoogle(NativeToken.Fail(err == "access_denied" ? "cancelled" : err)); return; }
                if (string.IsNullOrEmpty(code) || state != _state) { FinishGoogle(NativeToken.Fail("bad_redirect")); return; }
                StartCoroutine(ExchangeGoogleCode(code));
            };
#if UNITY_IOS && !UNITY_EDITOR
            ScrewClub_WebAuth(url, BackendConfig.GoogleIosScheme);
#else
            _webDone = null;
            FinishGoogle(NativeToken.Fail("iOS only"));
#endif
        }

        private IEnumerator ExchangeGoogleCode(string code)
        {
            var form = new WWWForm();
            form.AddField("code", code);
            form.AddField("client_id", BackendConfig.GoogleIosClientId);
            form.AddField("redirect_uri", BackendConfig.GoogleIosRedirect);
            form.AddField("code_verifier", _verifier);
            form.AddField("grant_type", "authorization_code");
            using (UnityWebRequest req = UnityWebRequest.Post("https://oauth2.googleapis.com/token", form))
            {
                req.timeout = BackendConfig.TimeoutSeconds;
                yield return req.SendWebRequest();
                var obj = SafeParse(req.downloadHandler != null ? req.downloadHandler.text : "");
                string idToken = obj != null ? Json.GetString(obj, "id_token", "") : "";
                if (req.result != UnityWebRequest.Result.Success || string.IsNullOrEmpty(idToken))
                {
                    string e = obj != null ? Json.GetString(obj, "error_description", Json.GetString(obj, "error", "")) : "";
                    Debug.Log("Screw Club Google token exchange failed: " + req.responseCode + " " + e + " " + req.error);
                    FinishGoogle(NativeToken.Fail(req.result == UnityWebRequest.Result.ConnectionError ? "network" : "token_exchange_failed"));
                    yield break;
                }
                FinishGoogle(new NativeToken { IdToken = idToken });
            }
        }

        // ------------------------------------------------------------------ Apple

        /// <summary>rawNonce comes from POST /auth/nonce; Apple gets its SHA-256 (lowercase hex).</summary>
        public void Apple(string rawNonce, Action<NativeToken> done)
        {
            if (_appleDone != null) return;
            _appleDone = done;
#if UNITY_IOS && !UNITY_EDITOR
            ScrewClub_AppleSignIn(Hex(Sha256(Encoding.UTF8.GetBytes(rawNonce ?? ""))));
#else
            FinishApple(NativeToken.Fail("Sign in with Apple works on iPhone only."));
#endif
        }

        private void FinishApple(NativeToken t)
        {
            Action<NativeToken> d = _appleDone;
            _appleDone = null;
            if (d != null) d(t);
        }

        // ------------------------------------------------------------------ messages from iOS (UnitySendMessage)

        public void OnAppleResult(string json)
        {
            var o = SafeParse(json);
            if (o == null) { FinishApple(NativeToken.Fail("bad_result")); return; }
            FinishApple(new NativeToken
            {
                IdToken = Json.GetString(o, "identity_token", ""),
                AuthorizationCode = Json.GetString(o, "authorization_code", ""),
                DisplayName = Json.GetString(o, "name", ""),
                Error = Json.GetString(o, "error", "")
            });
        }

        public void OnWebAuthResult(string json)
        {
            var o = SafeParse(json);
            Action<NativeToken> d = _webDone;
            _webDone = null;
            if (d == null) return;
            if (o == null) { d(NativeToken.Fail("bad_result")); return; }
            d(new NativeToken { IdToken = Json.GetString(o, "url", ""), Error = Json.GetString(o, "error", "") });
        }

        // ------------------------------------------------------------------ helpers

        private static Dictionary<string, object> SafeParse(string text)
        {
            try { return string.IsNullOrEmpty(text) ? null : Json.Parse(text) as Dictionary<string, object>; }
            catch (Exception) { return null; }
        }

        private static Dictionary<string, string> Query(string url)
        {
            var d = new Dictionary<string, string>();
            int q = url.IndexOf('?');
            if (q < 0) return d;
            string s = url.Substring(q + 1);
            int hash = s.IndexOf('#');
            if (hash >= 0) s = s.Substring(0, hash);
            foreach (string part in s.Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                d[Uri.UnescapeDataString(part.Substring(0, eq))] = Uri.UnescapeDataString(part.Substring(eq + 1).Replace('+', ' '));
            }
            return d;
        }

        private static byte[] Sha256(byte[] data) { using (var h = SHA256.Create()) return h.ComputeHash(data); }

        private static string Hex(byte[] b)
        {
            var sb = new StringBuilder(b.Length * 2);
            foreach (byte x in b) sb.Append(x.ToString("x2"));
            return sb.ToString();
        }

        private static string Base64Url(byte[] b) { return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }

        private static string RandomUrlSafe(int bytes)
        {
            var b = new byte[bytes];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
            return Base64Url(b);
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern bool ScrewClub_AppleAvailable();
        [DllImport("__Internal")] private static extern void ScrewClub_AppleSignIn(string hashedNonce);
        [DllImport("__Internal")] private static extern void ScrewClub_WebAuth(string url, string callbackScheme);
#endif
    }
}
