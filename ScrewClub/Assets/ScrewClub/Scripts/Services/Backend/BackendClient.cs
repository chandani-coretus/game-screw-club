// Screw Club - HTTP client for the BlueFeral Game Platform API (https://www.blueferal.com/api/v1).
//
// Every request carries X-Game-ID (screw_club), X-Platform and X-Client-Version. Player calls also
// carry "Authorization: Bearer <access token>"; an expired token is refreshed once automatically.
// All calls are asynchronous with a callback and NEVER block play: when the network or the server
// is unavailable the callback receives ok = false and the game carries on with its local data.
//
// No secrets live in the client: the game id and URL are public, tokens belong to the player.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using ScrewClub.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace ScrewClub.Services.Online
{
    public static class BackendConfig
    {
        public const string BaseUrl = "https://www.blueferal.com/api/v1";
        public const string GameId = "screw_club";
        public const int TimeoutSeconds = 12;

        // Google OAuth client ids (public identifiers, not secrets). The Web id is the audience of Android ID tokens.
        public const string GoogleWebClientId = "157104283296-enu4i6iido3ashrbu4p20t6mhphcl14b.apps.googleusercontent.com";
        public const string GoogleIosClientId = "157104283296-hmqsd9t0kr7th9cj60sg3qb375vmvjd9.apps.googleusercontent.com";
        public const string GoogleIosScheme = "com.googleusercontent.apps.157104283296-hmqsd9t0kr7th9cj60sg3qb375vmvjd9";
        public const string GoogleIosRedirect = GoogleIosScheme + ":/oauth2redirect";

        /// <summary>
        /// Sign-in (/auth), account (/account) and purchase (/iap) routes are shared by every game.
        /// Everything else is served per game under /api/v1/&lt;game id&gt;/..., e.g. /api/v1/screw_club/progress.
        /// </summary>
        public static string Url(string path)
        {
            bool shared = path.StartsWith("/auth/") || path.StartsWith("/account/") || path.StartsWith("/iap/");
            return BaseUrl + (shared ? "" : "/" + GameId) + path;
        }

        public static string Platform
        {
            get
            {
#if UNITY_EDITOR
                return "editor";
#elif UNITY_ANDROID
                return "android";
#elif UNITY_IOS
                return "ios";
#else
                return "web";
#endif
            }
        }
    }

    /// <summary>Result of one API call. Data is the parsed "data" field (Dictionary / List / value).</summary>
    public sealed class ApiResponse
    {
        public bool Ok;
        public long Status;          // HTTP status, 0 = no connection
        public object Data;
        public string ErrorCode;     // e.g. "version_conflict", "invalid_code", "network"
        public string ErrorMessage;
        public object ErrorDetails;
        public DateTime? ServerDateUtc; // from the HTTP Date header

        public Dictionary<string, object> Obj { get { return Data as Dictionary<string, object>; } }
    }

    public sealed class BackendClient : MonoBehaviour
    {
        public static BackendClient I { get; private set; }

        private const string KeyAccess = "sc_api_access", KeyRefresh = "sc_api_refresh", KeyUser = "sc_api_user", KeyEmail = "sc_api_email";

        public string AccessToken { get; private set; }
        public string RefreshToken { get; private set; }
        public string UserId { get; private set; }
        public string Email { get; private set; }
        public bool SignedIn { get { return !string.IsNullOrEmpty(RefreshToken); } }
        public string SessionId { get; private set; }
        /// <summary>Last time the server answered at all (for the "online" indicator and tests).</summary>
        public bool Reachable { get; private set; }
        public event Action SignInChanged;

        private bool _refreshing;
        private readonly List<Action<bool>> _refreshWaiters = new List<Action<bool>>();

        public static BackendClient Create(Transform parent)
        {
            if (I != null) return I;
            var go = new GameObject("Backend");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<BackendClient>();
            I.LoadTokens();
            I.SessionId = Guid.NewGuid().ToString("N");
            NativeSignIn.Create(parent);
            return I;
        }

        // ------------------------------------------------------------------ tokens

        private void LoadTokens()
        {
            AccessToken = PlayerPrefs.GetString(KeyAccess, "");
            RefreshToken = PlayerPrefs.GetString(KeyRefresh, "");
            UserId = PlayerPrefs.GetString(KeyUser, "");
            Email = PlayerPrefs.GetString(KeyEmail, "");
        }

        /// <summary>Stores the tokens of a TokenPair response ({access_token, refresh_token, user:{id,email}}).</summary>
        public void ApplyTokenPair(Dictionary<string, object> pair)
        {
            if (pair == null) return;
            AccessToken = Json.GetString(pair, "access_token", "");
            RefreshToken = Json.GetString(pair, "refresh_token", RefreshToken);
            var user = Json.Get(pair, "user") as Dictionary<string, object>;
            if (user != null)
            {
                UserId = Json.GetString(user, "id", UserId);
                Email = Json.GetString(user, "email", Email);
            }
            SaveTokens();
            if (SignInChanged != null) SignInChanged();
        }

        public void ClearTokens()
        {
            AccessToken = RefreshToken = UserId = Email = "";
            SaveTokens();
            if (SignInChanged != null) SignInChanged();
        }

        private void SaveTokens()
        {
            PlayerPrefs.SetString(KeyAccess, AccessToken ?? "");
            PlayerPrefs.SetString(KeyRefresh, RefreshToken ?? "");
            PlayerPrefs.SetString(KeyUser, UserId ?? "");
            PlayerPrefs.SetString(KeyEmail, Email ?? "");
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------------ requests

        public static string NewIdempotencyKey() { return Guid.NewGuid().ToString("N"); }

        /// <summary>Calls the API. auth = send the player's token (and refresh it once if it expired).</summary>
        public void Send(string method, string path, object body, bool auth, Action<ApiResponse> done, string idempotencyKey = null)
        {
            if (auth && !SignedIn)
            {
                if (done != null) done(new ApiResponse { Ok = false, ErrorCode = "not_signed_in", ErrorMessage = "Not signed in" });
                return;
            }
            StartCoroutine(Run(method, path, body, auth, idempotencyKey, true, done));
        }

        private IEnumerator Run(string method, string path, object body, bool auth, string idem, bool mayRefresh, Action<ApiResponse> done)
        {
            string url = BackendConfig.Url(path);
            using (var req = new UnityWebRequest(url, method))
            {
                req.downloadHandler = new DownloadHandlerBuffer();
                if (body != null)
                {
                    req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(Json.Write(body)));
                    req.SetRequestHeader("Content-Type", "application/json");
                }
                req.SetRequestHeader("Accept", "application/json");
                req.SetRequestHeader("X-Game-ID", BackendConfig.GameId);
                req.SetRequestHeader("X-Platform", BackendConfig.Platform);
                req.SetRequestHeader("X-Client-Version", Application.version);
                if (!string.IsNullOrEmpty(idem)) req.SetRequestHeader("Idempotency-Key", idem);
                if (auth && !string.IsNullOrEmpty(AccessToken)) req.SetRequestHeader("Authorization", "Bearer " + AccessToken);
                req.timeout = BackendConfig.TimeoutSeconds;

                yield return req.SendWebRequest();

                ApiResponse res = Parse(req);
                if (auth && mayRefresh && res.Status == 401 && !string.IsNullOrEmpty(RefreshToken))
                {
                    bool refreshed = false, finished = false;
                    Refresh(delegate (bool ok) { refreshed = ok; finished = true; });
                    while (!finished) yield return null;
                    if (refreshed)
                    {
                        yield return Run(method, path, body, auth, idem, false, done);
                        yield break;
                    }
                }
                if (!res.Ok && res.Status != 0)
                    Debug.Log("Screw Club API: " + method + " " + path + " -> " + res.Status + " " + res.ErrorCode + " " + res.ErrorMessage);
                if (done != null)
                {
                    try { done(res); }
                    catch (Exception e) { Debug.LogException(e); }
                }
            }
        }

        private ApiResponse Parse(UnityWebRequest req)
        {
            var res = new ApiResponse { Status = req.responseCode };
            string date = req.GetResponseHeader("Date");
            DateTime d;
            if (!string.IsNullOrEmpty(date) && DateTime.TryParse(date, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out d))
                res.ServerDateUtc = d;

            if (req.result == UnityWebRequest.Result.ConnectionError || req.responseCode == 0)
            {
                res.ErrorCode = "network";
                res.ErrorMessage = req.error;
                Reachable = false;
                return res;
            }
            Reachable = true;
            string text = req.downloadHandler != null ? req.downloadHandler.text : "";
            Dictionary<string, object> root = null;
            try { root = string.IsNullOrEmpty(text) ? null : Json.Parse(text) as Dictionary<string, object>; }
            catch (Exception) { root = null; }

            res.Ok = req.responseCode >= 200 && req.responseCode < 300;
            if (root != null)
            {
                res.Data = Json.Get(root, "data");
                var err = Json.Get(root, "error") as Dictionary<string, object>;
                if (err != null)
                {
                    res.Ok = false;
                    res.ErrorCode = Json.GetString(err, "code", "");
                    res.ErrorMessage = Json.GetString(err, "message", "");
                    res.ErrorDetails = Json.Get(err, "details");
                }
            }
            if (!res.Ok && string.IsNullOrEmpty(res.ErrorCode)) res.ErrorCode = "http_" + req.responseCode;
            return res;
        }

        /// <summary>Rotates the refresh token. Concurrent callers share one refresh.</summary>
        public void Refresh(Action<bool> done)
        {
            if (done != null) _refreshWaiters.Add(done);
            if (_refreshing) return;
            if (string.IsNullOrEmpty(RefreshToken)) { FinishRefresh(false); return; }
            _refreshing = true;
            var body = new Dictionary<string, object> { { "refresh_token", RefreshToken } };
            StartCoroutine(Run("POST", "/auth/refresh", body, false, null, false, delegate (ApiResponse r)
            {
                _refreshing = false;
                if (r.Ok) ApplyTokenPair(r.Obj);
                // a rejected refresh token (revoked, re-used or expired) ends the session; network errors keep it
                else if (r.Status == 401 || r.Status == 403) ClearTokens();
                FinishRefresh(r.Ok);
            }));
        }

        private void FinishRefresh(bool ok)
        {
            var waiters = new List<Action<bool>>(_refreshWaiters);
            _refreshWaiters.Clear();
            foreach (var w in waiters) w(ok);
        }

        // ------------------------------------------------------------------ analytics (fire and forget)

        public void TrackSession(string ev, long durationMs)
        {
            Send("POST", "/analytics/session", new Dictionary<string, object>
            {
                { "event", ev }, { "session_id", SessionId }, { "duration_ms", durationMs },
                { "properties", new Dictionary<string, object> { { "platform", BackendConfig.Platform }, { "version", Application.version } } }
            }, false, null);
        }

        public void TrackLevel(string ev, int levelId, int score, long durationMs, Dictionary<string, object> props)
        {
            Send("POST", "/analytics/level-event", new Dictionary<string, object>
            {
                { "event", ev }, { "level_id", LevelKey(levelId) }, { "score", score }, { "duration_ms", durationMs },
                { "session_id", SessionId }, { "properties", props ?? new Dictionary<string, object>() }
            }, false, null);
        }

        public static string LevelKey(int levelId) { return "level_" + levelId.ToString("000"); }
    }
}
