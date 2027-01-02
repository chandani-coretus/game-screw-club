# Screw Club – Phase 3 change list (1 Jan 2027)

Phase 3 = **rewards, shop, purchases, skins and the four new boosters**, following the plan (`Screw Club all phases report and production plan.docx`) and the decisions of 1 Jan 2027 (`Docs/Phase1/Phase1_Decisions.md`).
**No ad code was added.** The game only has *calling points* where your ad developer connects their ads (section 9). Test results: `Docs/Phase3/Phase3_TestChecklist.md`. Known issues: `Docs/Phase3/Phase3_KnownIssues.md`.

## 1. Home: all 5 buttons open real screens, with real red dots
| Button | Opens | Red dot when |
|---|---|---|
| Shop | Shop (Coins / Boosters / Bundles) | the Starter Pack is not bought yet (once a day, until the Shop is opened) |
| Skins | Skins (Screws / Wood / Boards / Outfits) | a skin in the shop is now affordable (once a day, until Skins is opened) |
| Map | Level Map (Phase 2) | never |
| Missions | Missions / Lucky Spin / Star Chest | the number of finished missions + today's free spin + full chests |
| Daily | 7-day reward calendar | today's reward is not claimed yet |

- The green **+** next to the coins (Home and in a level) opens the Shop. In a level the game pauses while it is open.
- The dots are worked out from the save file, not hard-coded, and update while Home is open (a new day can start).

## 2. 7-day reward calendar (Daily)
- Day 1: 50 coins · Day 2: 2 Undo · Day 3: 80 coins · Day 4: 40 logs + 1 Hint · Day 5: 120 coins · Day 6: 1 Extra Hole + 1 Remove Screw · **Day 7: 200 coins + 1 Hammer + the rare Emerald Screw skin** (if already owned: 300 coins more instead).
- One claim per calendar day. **Missing days never resets the calendar:** you just carry on from the next day. After day 7 it starts again at day 1.
- The window shows claimed days with a tick, today's tile in gold, and "Next reward in 5 h 12 min" after claiming.

## 3. Daily missions, Lucky Spin, Star Chest (Missions)
- **3 missions a day**, picked from the date (everyone gets the same ones that day): win levels, earn stars, 3-star wins, drop planks, use a booster, win without Undo, make a combo. They pay 20–40 coins each, the third is always the hardest. Replays count. "New missions in ..." shows when they change.
- **Lucky Spin:** one free spin a day on an 8-slice wheel: 20 / 50 / 100 / 150 coins, 30 logs, Undo, Hint or Extra Hole (chances 22/18/9/4/14/14/11/8 %). The prize is saved **before** the wheel turns, so closing the app mid-spin loses nothing.
- **Star Chest:** every 15 stars fill a chest: 60 coins and one booster (Hint, Undo, Extra Hole, Remove Screw, Hammer in turn). Players who update from Phase 2 get **one chest ready** as a welcome (not a pile for all their old stars).

## 4. Shop
- **Coins tab:** the Starter Pack (while not bought) and the 5 coin packs.
- **Boosters tab:** each booster with what it does, how many you have, and its coin price (Undo 40, Hint 60, Extra Hole 100, Hammer 150, Remove Screw 80). Not enough coins → the Coins tab.
- **Bundles tab:** Starter Pack, Remove Ads, Handy Kit, Pro Toolbox.
- **Restore Purchases** button (Coins and Bundles tabs, and Settings > Account).
- Product ids, contents and guide prices are the ones decided on 1 Jan 2027 (decision 7):

| Product id | Contents | Guide price | Type |
|---|---|---|---|
| `starter_pack` | 1,500 coins, 3 of every booster, Golden Screw skin | $1.99 | one time |
| `coins_600` … `coins_20000` | 600 / 1,800 / 4,000 / 9,000 / 20,000 coins | $0.99 – $24.99 | repeatable |
| `remove_ads` | no ads between levels + 500 coins | $3.99 | one time |
| `handy_kit` | 5 Undo, 5 Hint, 2 Extra Hole, 2 Hammer | $2.99 | repeatable |
| `pro_toolbox` | 15 Undo, 10 Hint, 5 Extra Hole, 5 Hammer, 5 Remove Screw | $6.99 | repeatable |

## 5. Real in-app purchases and Restore Purchases
- Uses **Unity In-App Purchasing 5.6.2** (Google Play Billing on Android, StoreKit on iOS). Local prices come from the store (e.g. "₹89.00"); the guide price shows until the store answers.
- **Release builds use the real store.** **Development builds use a clearly marked TEST store**: nothing is charged, and the Shop says in red "TEST STORE: nothing is charged". The hidden test panel can switch a development build to the real store (restart needed).
- Safe order: the store reports the payment → the contents are given **and saved** → then the purchase is confirmed to the store. A purchase paid but not finished (app closed) is delivered again at the next start and given then. Each store transaction is given **only once** (ids kept in the save), and one-time products can never be given twice.
- **Restore Purchases** gives back what lasts of one-time products (the Golden Screw skin, no ads between levels), not their coins again, so reinstalling and restoring cannot be used to farm coins.
- When the player is signed in, each receipt is also sent to the BlueFeral Game Platform (`/iap/purchase/verify`) for its records.
- **Before release:** the 9 products must be created in Google Play Console and App Store Connect with exactly these ids (see Known Issues).

## 6. Skins
- 18 skins in 4 groups, bought with coins and put on at once (every piece changes, also on the Home island and the map):
  - **Screws:** Steel (start), Brass 400, Copper 600, Black Iron 800, Ruby 1,200, Golden (Starter Pack only), Emerald (Day 7 chest only).
  - **Wood** (the board's frame): Maple (start), Oak, Cherry, Pine – 800 each.
  - **Boards:** Walnut (start), Birch, Ebony – 1,500 each.
  - **Outfits** (Maple's hard hat): Yellow (start), Red, Blue, Green – 2,000 each.
- Skins are looks only: they never change the puzzle.

## 7. Four new boosters (the tray now works fully)
- **Hint:** the hand points at the best next move (the screw, then the hole), taken from a shortest winning line from where you are. If no win is left it says so and the Hint is not used.
- **Extra Hole:** adds one empty hole on a free spot near the planks (never under a plank).
- **Hammer:** tap a plank to smash it off the board; the planks above it react.
- **Remove Screw** ("Unscrew" on the tray): tap a screw and it flies away for good; its plank swings or falls.
- Hammer and Remove Screw wait for a tap: their card glows gold and a tip says what to tap. Tapping the card again cancels (nothing used).
- A booster is only used up when it really worked. Boosters are not moves (stars are not affected) and **Undo takes them back** too.
- **None left → buy one for coins** straight from the tray (a small window with the price; not enough coins → the Shop). The game pauses while it is open. The No Moves Left window's Undo buys one for 40 coins if you have none.
- Boosters are off during the tutorial levels 1–3 (Undo still works). **No level ever needs a booster:** every level is checked solvable without them.

## 8. Settings: Game, Account and Help tabs
- At Home, Settings has three tabs:
  - **Game:** sound, music, vibration, graphics quality (as before), version.
  - **Account:** sign-in / cloud save status and button, **Restore Purchases**, **Delete Account**.
  - **Help:** How to Play (rules and all 5 boosters), **Privacy Policy** (https://www.blueferal.com/privacy), **Terms of Service** (https://www.blueferal.com/terms).
- In a level (Pause) the window is unchanged: settings plus Resume / Restart / Home.
- **Delete Account** asks first, then signs out and deletes the save, coins, boosters, skins and purchase records on the phone, and starts fresh. Deleting the *online* account needs a Game Platform address that does not exist yet: the calling point is ready (`OnlineSync.DeleteOnlineAccount`), see Known Issues and `Docs/BackendHandover.md`.

## 9. Ad calling points (no ads added)
`Scripts/Services/AdHooks.cs` – your ad developer sets three functions; until then no ad button is shown anywhere:
- `RewardedReady(placement)` / `ShowRewarded(placement, done)`: placements `booster_free` (free booster in the buy window), `shop_free_coins` (25 coins in the Shop), plus names reserved for `level_complete_double` and `no_moves_left_undo`.
- `ShowInterstitial(placement, done)`: called on **Next** after a win, only from level 20 on, at most every 3rd win, **never** after Remove Ads (decision 8). The win is saved before the ad.

## 10. Clubhouse: 3 more upgrades
- **Flagpole** (350 logs), **Water Barrel** (450), **Birdhouse** (600), after the Mailbox. The clubhouse now has 8 upgrades; the card says "Clubhouse complete!" after the last.

## 11. Save file version 4
New fields (older saves upgrade on load, nothing is lost): `dailyIndex`, `dailyLast`, `missionDate`, `missionProgress`, `missionClaimed`, `spinDate`, `chestsOpened`, `lastSeenDay`, `skinsOwned`, `skinScrew` / `skinWood` / `skinBoard` / `skinOutfit`, `removeAds`, `starterPack`, `purchaseIds`, `winsSinceAd`.
- Daily dates use the **server's clock** when online (phone clock offline). A phone clock set back never gives a new day: the game remembers the latest day seen.

## 12. Tests and tools
- 12 new automatic tests (58 in total): calendar, missions, spin chances, star chest, skins, shop ids, and the boosters on all 30 levels (Remove Screw, Hammer keeps every level winnable, Extra Hole finds a free spot in every level, following Hints wins).
- The hidden test panel (tap the logo 5 times, development builds) adds **Pretend next day** and the **test/real store** switch.
