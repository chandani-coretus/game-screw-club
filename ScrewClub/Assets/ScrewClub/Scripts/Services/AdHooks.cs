// Screw Club - calling points for adverts (Phase 3). The game contains NO ad code and no ad SDK: your ad developer fills in
// these hooks, following the ad rules decided on 1 Jan 2027 (Docs/Phase1/Phase1_Decisions.md, section 8):
//   * rewarded ads are always optional: double a level's reward, one free booster (up to 5 a day), one free Undo on
//     "No Moves Left", free coins in the Shop;
//   * short ads between levels only after a win, from level 20 on, at most one every 3 levels, never during a level, the
//     tutorial or a window the player has to answer; none at all after Remove Ads;
//   * the puzzle is saved before any ad and no level ever needs one.
// While RewardedReady returns false (the default) the game shows no ad buttons at all.

using System;

namespace ScrewClub.Services
{
    public static class AdHooks
    {
        public const string PlaceDoubleReward = "level_complete_double";
        public const string PlaceNoMovesUndo = "no_moves_left_undo";
        public const string PlaceFreeBooster = "booster_free";
        public const string PlaceShopCoins = "shop_free_coins";
        public const string PlaceBetweenLevels = "between_levels";

        /// <summary>Set by the ad developer: is a rewarded ad ready for this placement?</summary>
        public static Func<string, bool> RewardedReady = delegate { return false; };

        /// <summary>Set by the ad developer: shows a rewarded ad; call done(true) only if the player watched it to the end.</summary>
        public static Action<string, Action<bool>> ShowRewarded;

        /// <summary>Set by the ad developer: shows a short ad between levels; call done() when it closed.</summary>
        public static Action<string, Action> ShowInterstitial;

        public const int FreeBoostersPerDay = 5;
        public const int InterstitialFromLevel = 20, InterstitialEveryWins = 3;

        public static bool CanOfferRewarded(string placement)
        {
            return ShowRewarded != null && RewardedReady != null && RewardedReady(placement);
        }

        /// <summary>Short ad between levels allowed now? (after a win of level 20 or later, every 3rd win, not after Remove Ads)</summary>
        public static bool InterstitialDue(PlayerData d, int wonLevel)
        {
            return ShowInterstitial != null && !d.removeAds && wonLevel >= InterstitialFromLevel && d.winsSinceAd >= InterstitialEveryWins;
        }
    }
}
