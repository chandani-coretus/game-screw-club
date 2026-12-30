// Screw Club - the connection points (OnlineServices.cs) implemented with the BlueFeral Game Platform API.
// Switched on in OnlineServices.UsePlatform(). Everything falls back to local data when offline.

using System;
using System.Collections.Generic;
using ScrewClub.Core;
using UnityEngine;

namespace ScrewClub.Services.Online
{
    /// <summary>
    /// Player account. Play never needs an account: SignIn() silently restores a saved session.
    /// Players can sign in with an emailed code (Settings > Account) to get cloud save and leaderboards.
    /// </summary>
    public sealed class PlatformAccount : IPlayerAccount
    {
        private readonly LocalPlayerAccount _local = new LocalPlayerAccount();
        private string _name = "";

        private static BackendClient Api { get { return BackendClient.I; } }

        public bool SignedIn { get { return Api != null && Api.SignedIn; } }
        public string Email { get { return Api != null ? Api.Email : ""; } }
        public string PlayerId { get { return SignedIn && !string.IsNullOrEmpty(Api.UserId) ? Api.UserId : _local.PlayerId; } }
        public string DisplayName { get { return SignedIn && !string.IsNullOrEmpty(_name) ? _name : _local.DisplayName; } }

        /// <summary>Restores the saved session (no window). done(true) when a session is active.</summary>
        public void SignIn(Action<bool> done)
        {
            if (!SignedIn) { if (done != null) done(false); return; }
            Api.Send("GET", "/auth/me", null, true, delegate (ApiResponse r)
            {
                if (r.Ok) ReadMe(r.Obj);
                if (done != null) done(r.Ok);
            });
        }

        private void ReadMe(Dictionary<string, object> me)
        {
            if (me == null) return;
            var user = Json.Get(me, "user") as Dictionary<string, object>;
            var profile = Json.Get(me, "profile") as Dictionary<string, object>;
            if (profile != null) _name = Json.GetString(profile, "display_name", _name);
            if (string.IsNullOrEmpty(_name) && user != null) _name = Json.GetString(user, "display_name", "");
        }

        /// <summary>Step 1: email a 6-digit code. done(ok, message for the player).</summary>
        public void RequestCode(string email, Action<bool, string> done)
        {
            Api.Send("POST", "/auth/email/request-code", new Dictionary<string, object> { { "email", email.Trim() } }, false,
                delegate (ApiResponse r) { done(r.Ok, r.Ok ? "We sent a code to " + email.Trim() : Friendly(r)); });
        }

        /// <summary>Step 2: check the code and sign in.</summary>
        public void VerifyCode(string email, string code, Action<bool, string> done)
        {
            Api.Send("POST", "/auth/email/verify-code",
                new Dictionary<string, object> { { "email", email.Trim() }, { "code", code.Trim() } }, false,
                delegate (ApiResponse r)
                {
                    if (r.Ok)
                    {
                        Api.ApplyTokenPair(r.Obj);
                        var profile = Json.Get(r.Obj, "profile") as Dictionary<string, object>;
                        if (profile != null) _name = Json.GetString(profile, "display_name", "");
                    }
                    done(r.Ok, r.Ok ? "Signed in" : Friendly(r));
                });
        }

        /// <summary>"Continue with Google": the phone's Google sign-in, then the platform checks the ID token.</summary>
        public void ContinueWithGoogle(Action<bool, string> done)
        {
            NativeSignIn.I.Google(delegate (NativeToken t)
            {
                if (!t.Ok) { done(false, t.Cancelled ? "" : NativeMessage(t.Error)); return; }
                var body = new Dictionary<string, object> { { "id_token", t.IdToken } };
                if (!string.IsNullOrEmpty(t.DisplayName)) body["display_name"] = Clip(t.DisplayName);
                Api.Send("POST", "/auth/google", body, false, delegate (ApiResponse r) { Finish(r, done); });
            });
        }

        /// <summary>"Continue with Apple" (iPhone): server nonce, Apple sign-in, then the platform checks the token.</summary>
        public void ContinueWithApple(Action<bool, string> done)
        {
            Api.Send("POST", "/auth/nonce", null, false, delegate (ApiResponse n)
            {
                string nonce = n.Ok && n.Obj != null ? Json.GetString(n.Obj, "nonce", "") : "";
                if (string.IsNullOrEmpty(nonce)) { done(false, Friendly(n)); return; }
                NativeSignIn.I.Apple(nonce, delegate (NativeToken t)
                {
                    if (!t.Ok) { done(false, t.Cancelled ? "" : NativeMessage(t.Error)); return; }
                    var body = new Dictionary<string, object> { { "identity_token", t.IdToken }, { "nonce", nonce } };
                    if (!string.IsNullOrEmpty(t.AuthorizationCode)) body["authorization_code"] = t.AuthorizationCode;
                    if (!string.IsNullOrEmpty(t.DisplayName)) body["display_name"] = Clip(t.DisplayName);
                    Api.Send("POST", "/auth/apple", body, false, delegate (ApiResponse r) { Finish(r, done); });
                });
            });
        }

        private void Finish(ApiResponse r, Action<bool, string> done)
        {
            if (r.Ok)
            {
                Api.ApplyTokenPair(r.Obj);
                var profile = Json.Get(r.Obj, "profile") as Dictionary<string, object>;
                if (profile != null) _name = Json.GetString(profile, "display_name", "");
                if (string.IsNullOrEmpty(_name))
                {
                    var user = Json.Get(r.Obj, "user") as Dictionary<string, object>;
                    if (user != null) _name = Json.GetString(user, "display_name", "");
                }
            }
            done(r.Ok, r.Ok ? "Signed in" : Friendly(r));
        }

        private static string Clip(string s) { return s.Length > 64 ? s.Substring(0, 64) : s; }

        private static string NativeMessage(string error)
        {
            if (error == "network") return "No connection. Please try again.";
            return "Sign-in did not work. Please try again.";
        }

        public void SignOut(Action done)
        {
            if (!SignedIn) { if (done != null) done(); return; }
            Api.Send("POST", "/auth/logout", new Dictionary<string, object>(), true, delegate (ApiResponse r)
            {
                Api.ClearTokens();
                _name = "";
                if (done != null) done();
            });
        }

        public static string Friendly(ApiResponse r)
        {
            if (r.ErrorCode == "network") return "No connection. Please try again.";
            if (r.Status == 429) return "Too many tries. Please wait a minute.";
            if (!string.IsNullOrEmpty(r.ErrorMessage)) return r.ErrorMessage;
            return "Something went wrong (" + r.Status + ").";
        }
    }

    /// <summary>Cloud save: one progress slot "main" holding the whole save file.</summary>
    public sealed class PlatformCloudSave : ICloudSave
    {
        public const string Slot = "main";
        private string _id;
        private int _version;

        private static BackendClient Api { get { return BackendClient.I; } }

        public void Upload(string saveJson, long savedAtUnix, Action<bool> done)
        {
            if (Api == null || !Api.SignedIn) { if (done != null) done(false); return; }
            object data;
            try { data = Json.Parse(saveJson); } catch (Exception) { if (done != null) done(false); return; }
            string at = DateTimeOffset.FromUnixTimeSeconds(savedAtUnix).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ");
            if (_id == null) { FindSlot(delegate { Write(data, at, true, done); }); return; }
            Write(data, at, true, done);
        }

        private void Write(object data, string at, bool retryOnConflict, Action<bool> done)
        {
            if (_id == null)
            {
                Api.Send("POST", "/progress", new Dictionary<string, object> { { "slot", Slot }, { "data", data }, { "client_updated_at", at } }, true,
                    delegate (ApiResponse r)
                    {
                        if (r.Ok) Remember(r.Obj);
                        else if (r.Status == 409 && retryOnConflict) { FindSlot(delegate { Write(data, at, false, done); }); return; }
                        if (done != null) done(r.Ok);
                    });
                return;
            }
            Api.Send("PUT", "/progress/" + _id, new Dictionary<string, object> { { "data", data }, { "version", _version }, { "client_updated_at", at } }, true,
                delegate (ApiResponse r)
                {
                    if (r.Ok) Remember(r.Obj);
                    else if (r.Status == 409 && retryOnConflict)
                    {
                        // someone else (another device) saved first: this device's copy is the newest, base it on theirs
                        var details = r.ErrorDetails as Dictionary<string, object>;
                        var server = details != null ? Json.Get(details, "server") as Dictionary<string, object> : null;
                        if (server != null) { Remember(server); Write(data, at, false, done); }
                        else FindSlot(delegate { Write(data, at, false, done); });
                        return;
                    }
                    if (done != null) done(r.Ok);
                });
        }

        public void Download(Action<string, long> done)
        {
            if (Api == null || !Api.SignedIn) { done(null, 0); return; }
            Api.Send("GET", "/progress", null, true, delegate (ApiResponse r)
            {
                Dictionary<string, object> rec = r.Ok ? PickSlot(r.Obj) : null;
                if (rec == null) { done(null, 0); return; }
                Remember(rec);
                object data = Json.Get(rec, "data");
                long at = ParseUnix(Json.GetString(rec, "client_updated_at", "")) ?? ParseUnix(Json.GetString(rec, "updated_at", "")) ?? 0;
                done(data != null ? Json.Write(data) : null, at);
            });
        }

        private void FindSlot(Action then)
        {
            Api.Send("GET", "/progress", null, true, delegate (ApiResponse r)
            {
                Dictionary<string, object> rec = r.Ok ? PickSlot(r.Obj) : null;
                if (rec != null) Remember(rec);
                then();
            });
        }

        private static Dictionary<string, object> PickSlot(Dictionary<string, object> list)
        {
            var items = list != null ? Json.Get(list, "items") as List<object> : null;
            if (items == null) return null;
            foreach (object o in items)
            {
                var rec = o as Dictionary<string, object>;
                if (rec != null && Json.GetString(rec, "slot", "") == Slot) return rec;
            }
            return null;
        }

        private void Remember(Dictionary<string, object> rec)
        {
            if (rec == null) return;
            _id = Json.GetString(rec, "id", _id);
            _version = Json.GetInt(rec, "version", _version);
        }

        private static long? ParseUnix(string iso)
        {
            DateTimeOffset d;
            if (string.IsNullOrEmpty(iso) || !DateTimeOffset.TryParse(iso, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AssumeUniversal, out d)) return null;
            if (d.Year < 2000) return null;
            return d.ToUnixTimeSeconds();
        }
    }

    public sealed class PlatformLeaderboard : ILeaderboard
    {
        private static BackendClient Api { get { return BackendClient.I; } }

        public void SubmitScore(string board, int score, Action<bool> done)
        {
            if (Api == null || !Api.SignedIn) { if (done != null) done(false); return; }
            Api.Send("POST", "/leaderboards/submit-score", new Dictionary<string, object> { { "leaderboard_id", board }, { "score", score } }, true,
                delegate (ApiResponse r) { if (done != null) done(r.Ok); }, BackendClient.NewIdempotencyKey());
        }

        public void GetTop(string board, int count, Action<List<LeaderboardEntry>> done)
        {
            Api.Send("GET", "/leaderboards/" + Uri.EscapeDataString(board) + "?limit=" + Mathf.Clamp(count, 1, 100), null, false, delegate (ApiResponse r)
            {
                var list = new List<LeaderboardEntry>();
                var entries = r.Ok && r.Obj != null ? Json.Get(r.Obj, "entries") as List<object> : null;
                if (entries != null)
                    foreach (object o in entries)
                    {
                        var e = o as Dictionary<string, object>;
                        if (e == null) continue;
                        list.Add(new LeaderboardEntry
                        {
                            PlayerId = Json.GetString(e, "profile_id", ""),
                            DisplayName = Json.GetString(e, "display_name", "Club Member"),
                            Score = Json.GetInt(e, "score", 0),
                            Rank = Json.GetInt(e, "rank", list.Count + 1)
                        });
                    }
                done(list);
            });
        }
    }

    /// <summary>Server time from the HTTP Date header of a light public call; phone clock when offline.</summary>
    public sealed class PlatformServerTime : IServerTime
    {
        public void GetUtcNow(Action<DateTime, bool> done)
        {
            BackendClient.I.Send("GET", "/game/version", null, false, delegate (ApiResponse r)
            {
                if (r.ServerDateUtc.HasValue) done(r.ServerDateUtc.Value, true);
                else done(DateTime.UtcNow, false);
            });
        }
    }

    /// <summary>Store receipt check: POST /iap/purchase/verify. Needs a signed-in player (require_account_binding).</summary>
    public sealed class PlatformPurchaseVerifier : IPurchaseVerifier
    {
        public void Verify(PurchaseReceipt receipt, Action<bool> done)
        {
            var api = BackendClient.I;
            if (api == null || !api.SignedIn || receipt == null) { done(false); return; }
            bool apple = receipt.Store == "AppStore";
            var body = new Dictionary<string, object>
            {
                { "platform", apple ? "ios" : "android" },
                { "product_id", receipt.ProductId },
                { "transaction_id", receipt.TransactionId ?? "" },
                { "package_name", Application.identifier }
            };
            if (apple) body["signed_transaction_info"] = receipt.Payload ?? "";
            else body["purchase_token"] = receipt.Payload ?? "";
            api.Send("POST", "/iap/purchase/verify", body, true, delegate (ApiResponse r)
            {
                string status = r.Ok && r.Obj != null ? Json.GetString(r.Obj, "status", "") : "";
                done(status == "granted" || status == "already_granted");
            }, BackendClient.NewIdempotencyKey());
        }
    }

    /// <summary>Remote settings: client-scope config "gameplay" from GET /game/config, cached on the device.</summary>
    public sealed class PlatformRemoteSettings : IRemoteSettings
    {
        private const string CacheKey = "sc_remote_settings";
        private readonly LocalRemoteSettings _defaults = new LocalRemoteSettings();
        private Dictionary<string, object> _values = new Dictionary<string, object>();
        public Dictionary<string, object> AuthProviders { get; private set; }

        public PlatformRemoteSettings()
        {
            try
            {
                string cached = PlayerPrefs.GetString(CacheKey, "");
                if (!string.IsNullOrEmpty(cached)) _values = Json.Parse(cached) as Dictionary<string, object> ?? _values;
            }
            catch (Exception) { }
        }

        public void Fetch(Action<bool> done)
        {
            BackendClient.I.Send("GET", "/game/config", null, false, delegate (ApiResponse r)
            {
                var cfg = r.Ok && r.Obj != null ? Json.Get(r.Obj, "config") as Dictionary<string, object> : null;
                var gameplay = cfg != null ? Json.Get(cfg, "gameplay") as Dictionary<string, object> : null;
                if (r.Ok && r.Obj != null) AuthProviders = Json.Get(r.Obj, "auth_providers") as Dictionary<string, object>;
                if (gameplay != null)
                {
                    _values = gameplay;
                    PlayerPrefs.SetString(CacheKey, Json.Write(gameplay));
                    PlayerPrefs.Save();
                }
                if (done != null) done(gameplay != null);
            });
        }

        public int GetInt(string key, int fallback)
        {
            object v;
            if (_values.TryGetValue(key, out v) && v is double) return (int)(double)v;
            return _defaults.GetInt(key, fallback);
        }

        public bool GetBool(string key, bool fallback)
        {
            object v;
            if (_values.TryGetValue(key, out v) && v is bool) return (bool)v;
            return _defaults.GetBool(key, fallback);
        }

        public string GetString(string key, string fallback)
        {
            object v;
            if (_values.TryGetValue(key, out v) && v != null) return v is string ? (string)v : Json.Write(v).Trim();
            return _defaults.GetString(key, fallback);
        }
    }
}
