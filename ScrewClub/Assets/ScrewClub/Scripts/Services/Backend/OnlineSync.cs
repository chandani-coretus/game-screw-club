// Screw Club - when the game talks to the Game Platform. All calls are fire-and-forget: play never waits.
//
//   start-up         : remote settings, version check, session_start, silent sign-in, cloud save check
//   level start      : analytics level_start
//   level won        : progress/complete-level, leaderboards (total_stars, levels_completed), cloud upload
//   level failed     : analytics level_fail
//   app to background: session_end, cloud upload

using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrewClub.Services.Online
{
    public sealed class OnlineSync
    {
        private readonly SaveService _save;
        private float _sessionStart;
        private float _levelStart;
        private bool _backgrounded; // Android also reports a resume at launch: only count real returns

        /// <summary>The cloud copy is newer and has more progress: the UI asks which one to keep.</summary>
        public Action<string, PlayerData> CloudConflict;
        /// <summary>The server says this version is no longer supported.</summary>
        public Action<string> UpdateRequired;
        public event Action Synced;

        public PlatformAccount Account { get { return OnlineServices.Account as PlatformAccount; } }

        public OnlineSync(SaveService save, Transform parent)
        {
            _save = save;
            BackendClient.Create(parent);
            OnlineServices.UsePlatform();
        }

        public void Start()
        {
            _sessionStart = Time.realtimeSinceStartup;
            OnlineServices.RemoteSettings.Fetch(null);
            BackendClient.I.TrackSession("start", 0);
            BackendClient.I.Send("GET", "/game/version", null, false, delegate (ApiResponse r)
            {
                if (r.Ok && r.Obj != null && ScrewClub.Core.Json.GetBool(r.Obj, "update_required", false) && UpdateRequired != null)
                    UpdateRequired(ScrewClub.Core.Json.GetString(r.Obj, "store_url", ""));
            });
            OnlineServices.Account.SignIn(delegate (bool ok) { if (ok) CheckCloud(); });
        }

        /// <summary>After sign-in: take the cloud copy, keep the device copy, or ask.</summary>
        /// <summary>
        /// Calling point for deleting the player's online account (Settings > Account > Delete Account). The BlueFeral Game
        /// Platform has no published address for this yet (tried /api/v1/account and /account/me: both 404), so nothing is
        /// sent: the backend developer adds the request here (see Docs/BackendHandover.md). 'done' runs either way; the game
        /// then signs out and deletes everything on the phone.
        /// </summary>
        public void DeleteOnlineAccount(Action done)
        {
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: online account deletion not wired (no Game Platform address yet)");
            if (done != null) done();
        }

        public void CheckCloud()
        {
            OnlineServices.CloudSave.Download(delegate (string json, long at)
            {
                PlayerData cloud = null;
                if (!string.IsNullOrEmpty(json))
                {
                    try { cloud = JsonUtility.FromJson<PlayerData>(json); } catch (Exception) { cloud = null; }
                }
                PlayerData local = _save.Data;
                if (cloud == null) { UploadNow(); return; }               // first sign-in on any device
                bool cloudAhead = cloud.levelsCompleted > local.levelsCompleted || cloud.TotalStars > local.TotalStars;
                bool localAhead = local.levelsCompleted > cloud.levelsCompleted || local.TotalStars > cloud.TotalStars;
                if (cloudAhead && local.levelsCompleted == 0) { _save.AdoptJson(json); Fire(); return; } // fresh device
                if (cloudAhead && CloudConflict != null) { CloudConflict(json, cloud); return; }
                if (localAhead || at < local.savedAtUnix) UploadNow();
                else Fire();
            });
        }

        public void KeepCloud(string json) { if (_save.AdoptJson(json)) Fire(); }
        public void KeepDevice() { UploadNow(); }

        private void Fire() { if (Synced != null) Synced(); }

        public void UploadNow()
        {
            if (Account == null || !Account.SignedIn) return;
            _save.Flush();
            OnlineServices.CloudSave.Upload(_save.ToJson(), _save.Data.savedAtUnix > 0 ? _save.Data.savedAtUnix : DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                delegate (bool ok) { if (ok) Fire(); });
        }

        public void LevelStarted(int levelId)
        {
            _levelStart = Time.realtimeSinceStartup;
            BackendClient.I.TrackLevel("start", levelId, 0, 0, null);
        }

        public void LevelFailed(int levelId, string reason)
        {
            BackendClient.I.TrackLevel("fail", levelId, 0, DurationMs(), new Dictionary<string, object> { { "reason", reason } });
        }

        /// <summary>Score sent to the server: stars first, then fewer moves (higher is better).</summary>
        public static int Score(int stars, int moves) { return stars * 1000 + Mathf.Max(0, 999 - moves); }

        public void LevelWon(int levelId, int stars, int moves, bool hard)
        {
            long ms = DurationMs();
            int score = Score(stars, moves);
            BackendClient.I.TrackLevel("complete", levelId, score, ms,
                new Dictionary<string, object> { { "stars", stars }, { "moves", moves }, { "hard", hard } });
            if (Account == null || !Account.SignedIn) return;

            BackendClient.I.Send("POST", "/progress/complete-level", new Dictionary<string, object>
            {
                { "level_id", BackendClient.LevelKey(levelId) }, { "stars", stars }, { "score", score }, { "duration_ms", ms }
            }, true, null, BackendClient.NewIdempotencyKey());
            OnlineServices.Leaderboard.SubmitScore("total_stars", _save.Data.TotalStars, null);
            OnlineServices.Leaderboard.SubmitScore("levels_completed", _save.Data.levelsCompleted, null);
            UploadNow();
        }

        public void AppBackground()
        {
            _backgrounded = true;
            BackendClient.I.TrackSession("end", (long)((Time.realtimeSinceStartup - _sessionStart) * 1000));
            UploadNow();
        }

        public void AppForeground()
        {
            if (!_backgrounded) return;
            _backgrounded = false;
            _sessionStart = Time.realtimeSinceStartup;
            BackendClient.I.TrackSession("start", 0);
        }

        private long DurationMs() { return (long)((Time.realtimeSinceStartup - _levelStart) * 1000); }
    }
}
