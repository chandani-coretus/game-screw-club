// Screw Club - the player's wallet and daily extras (Phase 3): coins, logs and boosters, rewards, skins, the 7-day calendar,
// the daily missions, the free lucky spin and the star chest. The rules (what and when) live in ScrewClub.Core.Economy;
// this class keeps the state in the save file and tells the interface when something changed.

using System;
using System.Collections.Generic;
using ScrewClub.Core;
using ScrewClub.Services.Online;
using UnityEngine;

namespace ScrewClub.Services
{
    /// <summary>
    /// Today's date for daily rewards. Uses the server's clock when it answered (so changing the phone clock gives nothing),
    /// otherwise the phone clock. A day earlier than the latest day already seen counts as that latest day.
    /// </summary>
    public sealed class DayClock
    {
        private readonly SaveService _save;
        private TimeSpan _offset = TimeSpan.Zero;   // server time minus phone time
        public bool FromServer { get; private set; }

        public DayClock(SaveService save) { _save = save; }

        /// <summary>Asks the server for the time (BlueFeral Game Platform; phone clock when offline).</summary>
        public void Sync(Action done = null)
        {
            OnlineServices.ServerTime.GetUtcNow(delegate (DateTime utc, bool fromServer)
            {
                if (fromServer)
                {
                    _offset = utc - DateTime.UtcNow;
                    FromServer = true;
                    if (Debug.isDebugBuild) Debug.Log("Screw Club test: server time offset " + _offset.TotalSeconds.ToString("0") + " s");
                }
                if (done != null) done();
            });
        }

        public DateTime Now { get { return (DateTime.UtcNow + _offset).ToLocalTime(); } }

        /// <summary>Today as "yyyy-MM-dd", never earlier than a day already seen.</summary>
        public string Today
        {
            get
            {
                string t = Days.Key(Now);
                var d = _save.Data;
                if (!string.IsNullOrEmpty(d.lastSeenDay) && Days.Between(d.lastSeenDay, t) < 0) return d.lastSeenDay;
                if (d.lastSeenDay != t) { d.lastSeenDay = t; _save.MarkDirty(); }
                return t;
            }
        }

        /// <summary>Time until the next day starts (for "next reward in ...").</summary>
        public TimeSpan UntilTomorrow
        {
            get
            {
                DateTime n = Now;
                return n.Date.AddDays(1) - n;
            }
        }

        public static string Short(TimeSpan t)
        {
            if (t.TotalHours >= 1) return (int)t.TotalHours + " h " + t.Minutes + " min";
            return Math.Max(1, (int)Math.Ceiling(t.TotalMinutes)) + " min";
        }
    }

    public sealed class Wallet
    {
        private readonly SaveService _save;
        public readonly DayClock Clock;
        /// <summary>Something in the wallet changed (counters and red dots refresh).</summary>
        public event Action Changed;

        public Wallet(SaveService save)
        {
            _save = save;
            Clock = new DayClock(save);
        }

        private PlayerData D { get { return _save.Data; } }

        private void Saved()
        {
            _save.MarkDirty();
            _save.Flush();
            if (Changed != null) Changed();
        }

        // ------------------------------------------------------------------ coins and boosters

        public int Coins { get { return D.coins; } }

        /// <summary>Takes coins if there are enough. False (and nothing taken) otherwise.</summary>
        public bool Spend(int coins)
        {
            if (coins < 0 || D.coins < coins) return false;
            D.coins -= coins;
            Saved();
            return true;
        }

        public int Count(Booster b)
        {
            switch (b)
            {
                case Booster.Undo: return D.undo;
                case Booster.Hint: return D.hint;
                case Booster.ExtraHole: return D.extraHole;
                case Booster.Hammer: return D.hammer;
                default: return D.removeScrew;
            }
        }

        private void Add(Booster b, int n)
        {
            switch (b)
            {
                case Booster.Undo: D.undo = Math.Max(0, D.undo + n); break;
                case Booster.Hint: D.hint = Math.Max(0, D.hint + n); break;
                case Booster.ExtraHole: D.extraHole = Math.Max(0, D.extraHole + n); break;
                case Booster.Hammer: D.hammer = Math.Max(0, D.hammer + n); break;
                default: D.removeScrew = Math.Max(0, D.removeScrew + n); break;
            }
        }

        /// <summary>Uses one booster (after it really worked). Counts for the "use a booster" mission.</summary>
        public bool UseOne(Booster b)
        {
            if (Count(b) <= 0) return false;
            Add(b, -1);
            Track(MissionKind.UseBoosters, 1);
            Saved();
            return true;
        }

        /// <summary>Buys one booster for its coin price. False if there are not enough coins.</summary>
        public bool BuyBooster(Booster b)
        {
            int price = Boosters.Prices[(int)b];
            if (D.coins < price) return false;
            D.coins -= price;
            Add(b, 1);
            Saved();
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: bought " + Boosters.Ids[(int)b] + " for " + price + " coins, coins now " + D.coins);
            return true;
        }

        /// <summary>Gives a reward (daily calendar, spin, chest, mission, purchase).</summary>
        public void Grant(Reward r, string source)
        {
            if (r == null) return;
            D.coins += r.Coins;
            D.wood += r.Logs;
            for (int i = 0; i < Boosters.Count; i++) if (r.Boosters[i] != 0) Add((Booster)i, r.Boosters[i]);
            if (r.Skin != null) AddSkin(r.Skin);
            if (r.RemoveAds) D.removeAds = true;
            Saved();
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: reward from " + source + ": " + r.Describe() + " -> coins " + D.coins + " logs " + D.wood);
        }

        // ------------------------------------------------------------------ skins

        public bool OwnsSkin(string id)
        {
            SkinDef s = Skins.Find(id);
            if (s == null) return false;
            if (s.Default) return true;
            return Array.IndexOf(D.skinsOwned, id) >= 0;
        }

        private void AddSkin(string id)
        {
            if (OwnsSkin(id)) return;
            var l = new List<string>(D.skinsOwned);
            l.Add(id);
            D.skinsOwned = l.ToArray();
        }

        public string Equipped(SkinKind k)
        {
            switch (k)
            {
                case SkinKind.Screw: return D.skinScrew;
                case SkinKind.Wood: return D.skinWood;
                case SkinKind.Board: return D.skinBoard;
                default: return D.skinOutfit;
            }
        }

        public SkinDef EquippedSkin(SkinKind k)
        {
            SkinDef s = Skins.Find(Equipped(k));
            return s != null && OwnsSkin(s.Id) ? s : Skins.DefaultOf(k);
        }

        public bool Equip(string id)
        {
            SkinDef s = Skins.Find(id);
            if (s == null || !OwnsSkin(id)) return false;
            switch (s.Kind)
            {
                case SkinKind.Screw: D.skinScrew = id; break;
                case SkinKind.Wood: D.skinWood = id; break;
                case SkinKind.Board: D.skinBoard = id; break;
                default: D.skinOutfit = id; break;
            }
            Saved();
            return true;
        }

        /// <summary>Buys a skin for coins and puts it on. False if not for sale, already owned or not enough coins.</summary>
        public bool BuySkin(string id)
        {
            SkinDef s = Skins.Find(id);
            if (!Skins.ForSale(s) || OwnsSkin(id) || D.coins < s.Price) return false;
            D.coins -= s.Price;
            AddSkin(id);
            Equip(id);
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: bought skin " + id + " for " + s.Price + " coins");
            return true;
        }

        // ------------------------------------------------------------------ 7-day calendar

        public int DailyIndex { get { return DailyCalendar.Clamp(D.dailyIndex); } }
        public bool DailyReady { get { return DailyCalendar.CanClaim(D.dailyLast, Clock.Today); } }
        public Reward DailyRewardFor(int day) { return DailyCalendar.RewardFor(day, OwnsSkin(DailyCalendar.RareSkin)); }

        public Reward ClaimDaily()
        {
            string today = Clock.Today;
            if (!DailyCalendar.CanClaim(D.dailyLast, today)) return null;
            int day = DailyIndex;
            Reward r = DailyRewardFor(day);
            D.dailyIndex = DailyCalendar.Next(day);
            D.dailyLast = today;
            Grant(r, "daily day " + (day + 1));
            return r;
        }

        // ------------------------------------------------------------------ daily missions

        public MissionDef[] TodayMissions()
        {
            string today = Clock.Today;
            if (D.missionDate != today)
            {
                D.missionDate = today;
                D.missionProgress = new int[Missions.PerDay];
                D.missionClaimed = new int[Missions.PerDay];
                _save.MarkDirty();
            }
            return Missions.ForDay(today);
        }

        public int MissionProgress(int i) { TodayMissions(); return D.missionProgress[i]; }
        public bool MissionClaimed(int i) { TodayMissions(); return D.missionClaimed[i] != 0; }

        public bool MissionDone(int i)
        {
            MissionDef[] m = TodayMissions();
            return D.missionProgress[i] >= m[i].Target;
        }

        /// <summary>Counts progress for today's missions of this kind (Combo keeps the best, the others add up).</summary>
        public void Track(MissionKind kind, int amount)
        {
            if (amount <= 0) return;
            MissionDef[] m = TodayMissions();
            bool any = false;
            for (int i = 0; i < m.Length; i++)
            {
                if (m[i].Kind != kind || D.missionClaimed[i] != 0) continue;
                int before = D.missionProgress[i];
                int now = kind == MissionKind.Combo ? Math.Max(before, amount) : before + amount;
                D.missionProgress[i] = Math.Min(now, m[i].Target);
                if (D.missionProgress[i] != before) any = true;
            }
            if (!any) return;
            _save.MarkDirty();
            if (Changed != null) Changed();
        }

        public Reward ClaimMission(int i)
        {
            MissionDef[] m = TodayMissions();
            if (i < 0 || i >= m.Length || D.missionClaimed[i] != 0 || D.missionProgress[i] < m[i].Target) return null;
            D.missionClaimed[i] = 1;
            Reward r = Reward.Of(m[i].Coins);
            Grant(r, "mission " + (i + 1));
            return r;
        }

        public int MissionsReady
        {
            get
            {
                MissionDef[] m = TodayMissions();
                int n = 0;
                for (int i = 0; i < m.Length; i++) if (D.missionClaimed[i] == 0 && D.missionProgress[i] >= m[i].Target) n++;
                return n;
            }
        }

        // ------------------------------------------------------------------ lucky spin

        public bool SpinReady { get { return LuckySpin.FreeSpinReady(D.spinDate, Clock.Today); } }

        /// <summary>Uses today's free spin. Returns the prize index (the reward is already given), or -1.</summary>
        public int Spin(double roll)
        {
            string today = Clock.Today;
            if (!LuckySpin.FreeSpinReady(D.spinDate, today)) return -1;
            int i = LuckySpin.Pick(roll);
            D.spinDate = today;
            Grant(LuckySpin.Prizes[i].Reward, "lucky spin");
            return i;
        }

        // ------------------------------------------------------------------ star chest

        public int ChestsReady { get { return StarChest.Ready(D.TotalStars, D.chestsOpened); } }
        public int ChestProgress { get { return StarChest.Progress(D.TotalStars, D.chestsOpened); } }

        public Reward OpenChest()
        {
            if (ChestsReady <= 0) return null;
            Reward r = StarChest.RewardFor(D.chestsOpened);
            D.chestsOpened++;
            Grant(r, "star chest");
            return r;
        }

        // ------------------------------------------------------------------ red dots

        /// <summary>Things waiting on the Missions button: finished missions, the free spin and full chests.</summary>
        public int MissionsBadge { get { return MissionsReady + (SpinReady ? 1 : 0) + ChestsReady; } }

        // ------------------------------------------------------------------ purchases

        public bool AlreadyRewarded(string transactionId)
        {
            return !string.IsNullOrEmpty(transactionId) && Array.IndexOf(D.purchaseIds, transactionId) >= 0;
        }

        /// <summary>Gives a store product's contents once per transaction. False if that transaction was already rewarded.</summary>
        public bool GrantPurchase(ShopProduct p, string transactionId)
        {
            if (p == null) return false;
            if (AlreadyRewarded(transactionId)) return false;
            if (!p.Consumable && OwnsProduct(p.Id)) return false;  // one-time products: never twice
            if (!string.IsNullOrEmpty(transactionId))
            {
                var l = new List<string>(D.purchaseIds);
                l.Add(transactionId);
                if (l.Count > 100) l.RemoveAt(0);
                D.purchaseIds = l.ToArray();
            }
            if (p.Id == "starter_pack") D.starterPack = true;
            Grant(p.Reward, "purchase " + p.Id);
            return true;
        }

        /// <summary>
        /// Restore Purchases: gives back what lasts of a one-time product (the Golden Screw skin of the Starter Pack, no ads
        /// between levels), not its coins and boosters again, so reinstalling and restoring cannot be repeated for coins.
        /// False if there was nothing to give back.
        /// </summary>
        public bool RestoreProduct(ShopProduct p)
        {
            if (p == null || p.Consumable) return false;
            bool changed = false;
            if (p.Id == "starter_pack" && !D.starterPack) { D.starterPack = true; changed = true; }
            if (p.Reward.Skin != null && !OwnsSkin(p.Reward.Skin)) { AddSkin(p.Reward.Skin); changed = true; }
            if (p.Reward.RemoveAds && !D.removeAds) { D.removeAds = true; changed = true; }
            if (changed) Saved();
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: restore " + p.Id + (changed ? " given back" : " already owned"));
            return changed;
        }

        public bool OwnsProduct(string id)
        {
            if (id == "starter_pack") return D.starterPack;
            if (id == "remove_ads") return D.removeAds;
            return false;
        }
    }
}
