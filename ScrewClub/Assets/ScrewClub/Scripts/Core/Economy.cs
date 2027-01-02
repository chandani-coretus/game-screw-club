// Screw Club - the Phase 3 economy in plain C# (no Unity): boosters and their coin prices, the 7-day reward calendar,
// the three daily missions, the free lucky spin, the star chest, the cosmetic skins and the shop's real-money products.
// Prices and rewards follow Docs/Phase1/Phase1_Decisions.md (decided 1 Jan 2027) and the draft table of the Phase 1
// review page. The game applies a Reward to the save (Game/Wallet.cs); this file only decides what is given and when.

using System;
using System.Collections.Generic;
using System.Text;

namespace ScrewClub.Core
{
    public enum Booster { Undo = 0, Hint = 1, ExtraHole = 2, Hammer = 3, RemoveScrew = 4 }

    public static class Boosters
    {
        public const int Count = 5;
        public static readonly string[] Names = { "Undo", "Hint", "Extra Hole", "Hammer", "Remove Screw" };
        /// <summary>Names on the booster tray (Remove Screw keeps its short name, decision 6).</summary>
        public static readonly string[] TrayNames = { "Undo", "Hint", "Extra Hole", "Hammer", "Unscrew" };
        /// <summary>Coin prices (decision 6): the price follows the power, the Hammer (a whole plank) costs most.</summary>
        public static readonly int[] Prices = { 40, 60, 100, 150, 80 };
        public static readonly string[] Ids = { "undo", "hint", "extra_hole", "hammer", "remove_screw" };
        public static readonly string[] Help =
        {
            "Takes back your last move.",
            "Shows the next move of a winning solution.",
            "Adds one empty hole to the board.",
            "Tap a plank to smash it off the board.",
            "Tap a screw to take it off the board for good."
        };
    }

    /// <summary>Something the player receives: coins, logs, boosters and perhaps a skin.</summary>
    public sealed class Reward
    {
        public int Coins, Logs;
        public readonly int[] Boosters = new int[ScrewClub.Core.Boosters.Count];
        public string Skin;            // skin id, or null
        public bool RemoveAds;         // the Remove Ads product

        public static Reward Of(int coins, int logs = 0) { var r = new Reward(); r.Coins = coins; r.Logs = logs; return r; }

        public Reward With(Booster b, int n) { Boosters[(int)b] += n; return this; }
        public Reward WithSkin(string id) { Skin = id; return this; }

        public bool IsEmpty
        {
            get
            {
                if (Coins != 0 || Logs != 0 || Skin != null || RemoveAds) return false;
                foreach (int n in Boosters) if (n != 0) return false;
                return true;
            }
        }

        /// <summary>Short text such as "200 coins, 1 Hammer, Emerald Screw skin".</summary>
        public string Describe()
        {
            var parts = new List<string>();
            if (Coins > 0) parts.Add(Coins.ToString("#,0") + " coins");
            if (Logs > 0) parts.Add(Logs + " logs");
            for (int i = 0; i < Boosters.Length; i++)
                if (Boosters[i] > 0) parts.Add(Boosters[i] + " " + ScrewClub.Core.Boosters.Names[i] + (Boosters[i] > 1 && i != 0 ? "s" : ""));
            if (Skin != null) { SkinDef s = Skins.Find(Skin); parts.Add((s != null ? s.Name + (s.Kind == SkinKind.Screw ? " Screw" : "") : Skin) + " skin"); }
            if (RemoveAds) parts.Add("no ads between levels");
            return string.Join(", ", parts.ToArray());
        }
    }

    // ====================================================================== days

    /// <summary>Dates as "yyyy-MM-dd" text (what the save file stores).</summary>
    public static class Days
    {
        public static string Key(DateTime d) { return d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture); }

        public static bool TryParse(string key, out DateTime d)
        {
            return DateTime.TryParseExact(key ?? "", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out d);
        }

        /// <summary>Whole days from a to b (b later = positive). 0 if either is not a date.</summary>
        public static int Between(string a, string b)
        {
            DateTime da, db;
            if (!TryParse(a, out da) || !TryParse(b, out db)) return 0;
            return (int)Math.Round((db.Date - da.Date).TotalDays);
        }

        /// <summary>A number from a text that is the same on every platform and every run (string.GetHashCode is not).</summary>
        public static uint StableHash(string s)
        {
            uint h = 2166136261;
            foreach (char c in s ?? "") { h ^= c; h *= 16777619; }
            return h;
        }
    }

    // ====================================================================== 7-day calendar

    /// <summary>
    /// One reward a day for 7 days, then it starts again. Missing a day never resets it: the next claim is simply the next
    /// day of the calendar. One claim per calendar day. A clock set back to an earlier day gives nothing.
    /// </summary>
    public static class DailyCalendar
    {
        public const int Length = 7;
        public const string RareSkin = "screw_emerald";
        /// <summary>Coins given on day 7 instead of the rare skin once it is owned.</summary>
        public const int SkinOwnedCoins = 300;

        public static Reward RewardFor(int dayIndex, bool rareSkinOwned)
        {
            switch (dayIndex)
            {
                case 0: return Reward.Of(50);
                case 1: return Reward.Of(0).With(Booster.Undo, 2);
                case 2: return Reward.Of(80);
                case 3: return Reward.Of(0, 40).With(Booster.Hint, 1);
                case 4: return Reward.Of(120);
                case 5: return Reward.Of(0).With(Booster.ExtraHole, 1).With(Booster.RemoveScrew, 1);
                default:
                    // Day 7 chest: rare screw skin + 200 coins + a Hammer (review page draft)
                    Reward r = Reward.Of(200).With(Booster.Hammer, 1);
                    if (rareSkinOwned) r.Coins += SkinOwnedCoins; else r.Skin = RareSkin;
                    return r;
            }
        }

        public static bool CanClaim(string lastClaim, string today)
        {
            if (string.IsNullOrEmpty(lastClaim)) return true;
            return Days.Between(lastClaim, today) >= 1;
        }

        /// <summary>The calendar day after a claim of 'dayIndex'.</summary>
        public static int Next(int dayIndex) { return (Clamp(dayIndex) + 1) % Length; }

        public static int Clamp(int dayIndex) { return dayIndex < 0 || dayIndex >= Length ? 0 : dayIndex; }
    }

    // ====================================================================== daily missions

    public enum MissionKind { WinLevels, EarnStars, ThreeStarWins, DropPlanks, UseBoosters, WinWithoutUndo, Combo }

    public sealed class MissionDef
    {
        public MissionKind Kind;
        public int Target;
        public int Coins;
        public string Text
        {
            get
            {
                switch (Kind)
                {
                    case MissionKind.WinLevels: return "Win " + Target + (Target == 1 ? " level" : " levels");
                    case MissionKind.EarnStars: return "Earn " + Target + " stars";
                    case MissionKind.ThreeStarWins: return "Win " + Target + (Target == 1 ? " level" : " levels") + " with 3 stars";
                    case MissionKind.DropPlanks: return "Drop " + Target + " planks";
                    case MissionKind.UseBoosters: return "Use " + Target + (Target == 1 ? " booster" : " boosters");
                    case MissionKind.WinWithoutUndo: return "Win " + Target + (Target == 1 ? " level" : " levels") + " without Undo";
                    default: return "Drop " + Target + " planks in a row (combo)";
                }
            }
        }
    }

    /// <summary>
    /// Three missions a day, the same for everybody on the same date (picked from the date), each paying 20 to 40 coins.
    /// A new day brings three new missions; unclaimed rewards of the old day are lost, as in most daily-mission games.
    /// </summary>
    public static class Missions
    {
        public const int PerDay = 3;

        // kind, easy target, hard target, coins for easy, coins for hard
        private static readonly int[,] Table =
        {
            { (int)MissionKind.WinLevels,      3, 5,  20, 30 },
            { (int)MissionKind.EarnStars,      6, 12, 20, 35 },
            { (int)MissionKind.ThreeStarWins,  2, 4,  25, 40 },
            { (int)MissionKind.DropPlanks,     15, 30, 20, 30 },
            { (int)MissionKind.UseBoosters,    1, 2,  20, 30 },
            { (int)MissionKind.WinWithoutUndo, 2, 4,  25, 40 },
            { (int)MissionKind.Combo,          3, 4,  25, 40 },
        };

        public static MissionDef[] ForDay(string day)
        {
            uint h = Days.StableHash("missions:" + day);
            var picked = new List<int>();
            var result = new MissionDef[PerDay];
            int n = Table.GetLength(0);
            for (int i = 0; i < PerDay; i++)
            {
                int k = (int)(h % (uint)n);
                while (picked.Contains(k)) k = (k + 1) % n;
                picked.Add(k);
                h = h * 1103515245 + 12345;
                bool hard = i == PerDay - 1 || ((h >> 16) & 1) == 1; // the third mission of a day is always the bigger one
                h = h * 1103515245 + 12345;
                var m = new MissionDef();
                m.Kind = (MissionKind)Table[k, 0];
                m.Target = Table[k, hard ? 2 : 1];
                m.Coins = Table[k, hard ? 4 : 3];
                result[i] = m;
            }
            return result;
        }
    }

    // ====================================================================== lucky spin

    public sealed class SpinPrize
    {
        public string Label;
        public int Weight;             // chance out of the sum of all weights
        public Reward Reward;
    }

    /// <summary>A free spin once a day: 20 to 150 coins, logs or a booster (review page draft).</summary>
    public static class LuckySpin
    {
        public static readonly SpinPrize[] Prizes =
        {
            Prize("20", 22, Reward.Of(20)),
            Prize("Undo", 14, Reward.Of(0).With(Booster.Undo, 1)),
            Prize("50", 18, Reward.Of(50)),
            Prize("30 logs", 14, Reward.Of(0, 30)),
            Prize("100", 9, Reward.Of(100)),
            Prize("Hint", 11, Reward.Of(0).With(Booster.Hint, 1)),
            Prize("150", 4, Reward.Of(150)),
            Prize("Extra Hole", 8, Reward.Of(0).With(Booster.ExtraHole, 1)),
        };

        private static SpinPrize Prize(string label, int weight, Reward r)
        {
            var p = new SpinPrize(); p.Label = label; p.Weight = weight; p.Reward = r; return p;
        }

        public static int TotalWeight
        {
            get { int t = 0; foreach (SpinPrize p in Prizes) t += p.Weight; return t; }
        }

        /// <summary>The prize for a random number 0 <= roll < 1.</summary>
        public static int Pick(double roll)
        {
            if (roll < 0) roll = 0;
            int at = (int)(roll * TotalWeight);
            for (int i = 0; i < Prizes.Length; i++)
            {
                if (at < Prizes[i].Weight) return i;
                at -= Prizes[i].Weight;
            }
            return Prizes.Length - 1;
        }

        public static bool FreeSpinReady(string lastSpin, string today) { return DailyCalendar.CanClaim(lastSpin, today); }
    }

    // ====================================================================== star chest

    /// <summary>Every 15 stars fill the chest: 60 coins and one booster (the booster changes from chest to chest).</summary>
    public static class StarChest
    {
        public const int StarsPerChest = 15;
        private static readonly Booster[] Order = { Booster.Hint, Booster.Undo, Booster.ExtraHole, Booster.RemoveScrew, Booster.Hammer };

        public static int Ready(int totalStars, int opened) { return Math.Max(0, totalStars / StarsPerChest - opened); }

        /// <summary>Stars towards the next chest (0..14).</summary>
        public static int Progress(int totalStars, int opened)
        {
            if (Ready(totalStars, opened) > 0) return StarsPerChest;
            return totalStars - opened * StarsPerChest;
        }

        public static Reward RewardFor(int chestNumber) // chestNumber = chests opened before this one
        {
            return Reward.Of(60).With(Order[((chestNumber % Order.Length) + Order.Length) % Order.Length], 1);
        }
    }

    // ====================================================================== skins

    public enum SkinKind { Screw, Wood, Board, Outfit }

    public sealed class SkinDef
    {
        public string Id;
        public SkinKind Kind;
        public string Name;
        public int Price;              // coins; 0 = free (the starting look) or not for sale
        public string Source;          // null = shop; otherwise where it comes from ("Day 7 chest", "Starter Pack")
        public byte R, G, B;           // main colour
        public bool Default;
    }

    /// <summary>
    /// Cosmetics change only the look (brief, section 8). Screws: the screw heads. Wood: the raised frame of the board.
    /// Boards: the board's wood. Outfits: Maple's hard hat. Plank colours never change (they are part of the puzzle and of
    /// the colour-blind rule).
    /// </summary>
    public static class Skins
    {
        public static readonly SkinDef[] All =
        {
            S("screw_steel", SkinKind.Screw, "Steel", 0, null, 214, 218, 228, true),
            S("screw_brass", SkinKind.Screw, "Brass", 400, null, 222, 178, 92),
            S("screw_copper", SkinKind.Screw, "Copper", 600, null, 214, 128, 84),
            S("screw_black", SkinKind.Screw, "Black Iron", 800, null, 86, 88, 98),
            S("screw_ruby", SkinKind.Screw, "Ruby", 1200, null, 226, 70, 96),
            S("screw_golden", SkinKind.Screw, "Golden", 0, "Starter Pack", 252, 204, 64),
            S("screw_emerald", SkinKind.Screw, "Emerald", 0, "Day 7 chest", 64, 204, 132),

            S("wood_maple", SkinKind.Wood, "Maple", 0, null, 214, 140, 74, true),
            S("wood_oak", SkinKind.Wood, "Oak", 800, null, 188, 150, 96),
            S("wood_cherry", SkinKind.Wood, "Cherry", 800, null, 178, 82, 60),
            S("wood_pine", SkinKind.Wood, "Pine", 800, null, 236, 204, 140),

            S("board_walnut", SkinKind.Board, "Walnut", 0, null, 150, 92, 54, true),
            S("board_birch", SkinKind.Board, "Birch", 1500, null, 206, 170, 120),
            S("board_ebony", SkinKind.Board, "Ebony", 1500, null, 84, 60, 52),

            S("outfit_yellow", SkinKind.Outfit, "Yellow Hard Hat", 0, null, 255, 198, 44, true),
            S("outfit_red", SkinKind.Outfit, "Red Hard Hat", 2000, null, 232, 72, 60),
            S("outfit_blue", SkinKind.Outfit, "Blue Hard Hat", 2000, null, 72, 140, 232),
            S("outfit_green", SkinKind.Outfit, "Green Hard Hat", 2000, null, 92, 190, 84),
        };

        private static SkinDef S(string id, SkinKind k, string name, int price, string source, byte r, byte g, byte b, bool def = false)
        {
            var s = new SkinDef();
            s.Id = id; s.Kind = k; s.Name = name; s.Price = price; s.Source = source; s.R = r; s.G = g; s.B = b; s.Default = def;
            return s;
        }

        public static SkinDef Find(string id)
        {
            foreach (SkinDef s in All) if (s.Id == id) return s;
            return null;
        }

        public static SkinDef DefaultOf(SkinKind k)
        {
            foreach (SkinDef s in All) if (s.Kind == k && s.Default) return s;
            return null;
        }

        public static List<SkinDef> OfKind(SkinKind k)
        {
            var l = new List<SkinDef>();
            foreach (SkinDef s in All) if (s.Kind == k) l.Add(s);
            return l;
        }

        public static bool ForSale(SkinDef s) { return s != null && s.Price > 0 && s.Source == null; }
    }

    // ====================================================================== shop products (real money)

    public sealed class ShopProduct
    {
        public string Id;              // store product id (decision 7)
        public string Name;
        public string PriceUsd;        // guide price, shown until the store sends the local price
        public bool Consumable;        // false = one-time (Starter Pack, Remove Ads): Restore Purchases gives it back
        public Reward Reward;
        public string Tab;             // "Coins" or "Bundles"
    }

    public static class ShopCatalog
    {
        public static readonly ShopProduct[] Products =
        {
            P("starter_pack", "Starter Pack", "1.99", false, "Bundles",
              Reward.Of(1500).With(Booster.Undo, 3).With(Booster.Hint, 3).With(Booster.ExtraHole, 3).With(Booster.Hammer, 3).With(Booster.RemoveScrew, 3).WithSkin("screw_golden")),
            P("coins_600", "Pile of Coins", "0.99", true, "Coins", Reward.Of(600)),
            P("coins_1800", "Bag of Coins", "2.99", true, "Coins", Reward.Of(1800)),
            P("coins_4000", "Sack of Coins", "5.99", true, "Coins", Reward.Of(4000)),
            P("coins_9000", "Chest of Coins", "11.99", true, "Coins", Reward.Of(9000)),
            P("coins_20000", "Vault of Coins", "24.99", true, "Coins", Reward.Of(20000)),
            P("remove_ads", "Remove Ads", "3.99", false, "Bundles", RemoveAdsReward()),
            P("handy_kit", "Handy Kit", "2.99", true, "Bundles",
              Reward.Of(0).With(Booster.Undo, 5).With(Booster.Hint, 5).With(Booster.ExtraHole, 2).With(Booster.Hammer, 2)),
            P("pro_toolbox", "Pro Toolbox", "6.99", true, "Bundles",
              Reward.Of(0).With(Booster.Undo, 15).With(Booster.Hint, 10).With(Booster.ExtraHole, 5).With(Booster.Hammer, 5).With(Booster.RemoveScrew, 5)),
        };

        private static Reward RemoveAdsReward() { Reward r = Reward.Of(500); r.RemoveAds = true; return r; }

        private static ShopProduct P(string id, string name, string usd, bool consumable, string tab, Reward r)
        {
            var p = new ShopProduct(); p.Id = id; p.Name = name; p.PriceUsd = usd; p.Consumable = consumable; p.Tab = tab; p.Reward = r;
            return p;
        }

        public static ShopProduct Find(string id)
        {
            foreach (ShopProduct p in Products) if (p.Id == id) return p;
            return null;
        }
    }
}
