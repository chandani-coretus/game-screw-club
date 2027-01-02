// Screw Club - connection points for future online features.
//
// NO backend exists yet and none is built here. Each feature is an interface with a LOCAL
// sample implementation, so the game is fully playable offline. The Backend Developer replaces
// the local classes with real ones later (see Docs/BackendHandover.md). No addresses or keys
// are stored anywhere in this project.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrewClub.Services.Online
{
    // ------------------------------------------------------------------ interfaces

    /// <summary>Player account (anonymous id now; real sign-in later).</summary>
    public interface IPlayerAccount
    {
        string PlayerId { get; }
        string DisplayName { get; }
        void SignIn(Action<bool> done);
    }

    /// <summary>Cloud copy of the save file.</summary>
    public interface ICloudSave
    {
        void Upload(string saveJson, long savedAtUnix, Action<bool> done);
        /// <summary>Returns the newest cloud save (or null) and its time.</summary>
        void Download(Action<string, long> done);
    }

    public sealed class LeaderboardEntry
    {
        public string PlayerId;
        public string DisplayName;
        public int Score;
        public int Rank;
    }

    public interface ILeaderboard
    {
        void SubmitScore(string board, int score, Action<bool> done);
        void GetTop(string board, int count, Action<List<LeaderboardEntry>> done);
    }

    /// <summary>Trusted time for daily rewards (so changing the phone clock does not cheat).</summary>
    public interface IServerTime
    {
        void GetUtcNow(Action<DateTime, bool> done); // bool = came from the server
    }

    public sealed class PurchaseReceipt
    {
        public string ProductId;
        public string Store;        // "GooglePlay" or "AppStore"
        public string TransactionId;
        public string Payload;      // store receipt text
    }

    public interface IPurchaseVerifier
    {
        void Verify(PurchaseReceipt receipt, Action<bool> done);
    }

    public interface IRemoteSettings
    {
        void Fetch(Action<bool> done);
        int GetInt(string key, int fallback);
        bool GetBool(string key, bool fallback);
        string GetString(string key, string fallback);
    }

    // ------------------------------------------------------------------ local sample implementations

    public sealed class LocalPlayerAccount : IPlayerAccount
    {
        public string PlayerId
        {
            get
            {
                string id = PlayerPrefs.GetString("sc_local_player_id", "");
                if (string.IsNullOrEmpty(id))
                {
                    id = "local-" + Guid.NewGuid().ToString("N").Substring(0, 12);
                    PlayerPrefs.SetString("sc_local_player_id", id);
                    PlayerPrefs.Save();
                }
                return id;
            }
        }
        public string DisplayName { get { return "Club Member"; } }
        public void SignIn(Action<bool> done) { if (done != null) done(true); }
    }

    public sealed class LocalCloudSave : ICloudSave
    {
        public void Upload(string saveJson, long savedAtUnix, Action<bool> done) { if (done != null) done(false); }
        public void Download(Action<string, long> done) { if (done != null) done(null, 0); }
    }

    public sealed class LocalLeaderboard : ILeaderboard
    {
        public void SubmitScore(string board, int score, Action<bool> done) { if (done != null) done(false); }
        public void GetTop(string board, int count, Action<List<LeaderboardEntry>> done)
        {
            // sample data so leaderboard screens can be designed and tested offline
            var list = new List<LeaderboardEntry>();
            string[] names = { "Hazel", "Birch", "Pip", "Juniper", "Rowan" };
            for (int i = 0; i < Math.Min(count, names.Length); i++)
            {
                var e = new LeaderboardEntry();
                e.PlayerId = "sample-" + i; e.DisplayName = names[i]; e.Score = 900 - i * 120; e.Rank = i + 1;
                list.Add(e);
            }
            if (done != null) done(list);
        }
    }

    public sealed class LocalServerTime : IServerTime
    {
        public void GetUtcNow(Action<DateTime, bool> done) { if (done != null) done(DateTime.UtcNow, false); }
    }

    public sealed class LocalPurchaseVerifier : IPurchaseVerifier
    {
        // Placeholder purchases are always accepted locally. NEVER ship real purchases with this.
        public void Verify(PurchaseReceipt receipt, Action<bool> done) { if (done != null) done(true); }
    }

    public sealed class LocalRemoteSettings : IRemoteSettings
    {
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>
        {
            { "ads_enabled", "false" },
            { "daily_reward_coins", "25" }
            // booster prices come from the item catalog (each booster has its own price), not from one setting
        };
        public void Fetch(Action<bool> done) { if (done != null) done(false); }
        public int GetInt(string key, int fallback)
        {
            string v; int r;
            return _values.TryGetValue(key, out v) && int.TryParse(v, out r) ? r : fallback;
        }
        public bool GetBool(string key, bool fallback)
        {
            string v; bool r;
            return _values.TryGetValue(key, out v) && bool.TryParse(v, out r) ? r : fallback;
        }
        public string GetString(string key, string fallback)
        {
            string v;
            return _values.TryGetValue(key, out v) ? v : fallback;
        }
    }

    /// <summary>The one place where the game gets its online services. Swap implementations here.</summary>
    public static class OnlineServices
    {
        public static IPlayerAccount Account = new LocalPlayerAccount();
        public static ICloudSave CloudSave = new LocalCloudSave();
        public static ILeaderboard Leaderboard = new LocalLeaderboard();
        public static IServerTime ServerTime = new LocalServerTime();
        public static IPurchaseVerifier Purchases = new LocalPurchaseVerifier();
        public static IRemoteSettings RemoteSettings = new LocalRemoteSettings();

        /// <summary>Switches every connection point to the BlueFeral Game Platform (Backend/PlatformServices.cs).</summary>
        public static void UsePlatform()
        {
            Account = new PlatformAccount();
            CloudSave = new PlatformCloudSave();
            Leaderboard = new PlatformLeaderboard();
            ServerTime = new PlatformServerTime();
            Purchases = new PlatformPurchaseVerifier();
            RemoteSettings = new PlatformRemoteSettings();
        }
    }
}
