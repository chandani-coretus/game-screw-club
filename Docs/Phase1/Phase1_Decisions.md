# Screw Club – Phase 1 decisions

*Decided 1 Jan 2027, on your instruction to complete the decision list in the all-phases report. Where the choice was open, the decision follows the recommendation from the Phase 1 review page (`Docs/Phase1/ReviewPage/index.html`) and the fair-play rules of the original brief (`PROMPT.md`, section 9). Any of them can still be changed: tell us which, and nothing that depends on it has been built yet unless the table says so. The plan document (`Screw Club all phases report and production plan.docx`) shows all nine as closed.*

| # | Decision | What was decided | Why | What changed now |
|---|---|---|---|---|
| 1 | **Approve Phase 1 and start Phase 2** | **Approved.** Phase 1 is closed (see "Round 6" in `Docs/Stage1_TestChecklist.md`); Phase 2 is next | All Phase 1 work is delivered and tested; what is left needs a Mac, a real tablet or a listener (`Phase1_KnownIssues.md`) | Nothing in the game. No Phase 2 work has started yet |
| 2 | **New brief over the original** | **Confirmed.** No timers: every 10th level is a hard level instead. Remove Screw replaces Extra Time. Locked screws and keys, rusty screws and chained planks replace frozen screws, rope, glass planks and holes that open and close. Club members and badges stay parked until you ask for them | The game is already built this way (the booster tray has Unscrew, not Extra Time), and the new elements fit the solver | Backend setup script: the Extra Time booster and the `extra_time_seconds` setting were replaced by the Remove Screw booster. The timers of levels 10 and 20 are removed in Phase 2 |
| 3 | **Back button on Time's Up (R2-5)** | **Keep Home**, like the second button of every other window | Consistent; the window goes away with the timers in Phase 2 | Nothing (already so) |
| 4 | **Colour-blind plank colours (R4-3)** | **Level 20's top plank is yellow**; the palette stays | The only place where look-alike colours lay on top of each other. New levels are checked for this | Done in round 6 (`level_020.json`) |
| 5 | **Level map: Phase 2 or Phase 3** | **Phase 2** | The Map button already says "Phase 2". With 30 levels, players need to pick an old level to replay it for 3 stars, and the map shows the hard level at the end of each 10. It also lets testers jump to any level | Nothing yet: Phase 2 builds it (chapter signposts, current level, stars, hard levels) |
| 6 | **Booster prices (coins)** | **The draft prices: Undo 40, Hint 60, Remove Screw 80, Extra Hole 100, Hammer 150.** In the tray, Remove Screw keeps its short name "Unscrew" | The price follows the power: the Hammer removes a whole plank, so it must not cost less than an Extra Hole (the mockup's Hammer 80 did). At 20 coins for a 3-star win, about 400 coins a day buys one or two boosters without paying. Every level stays solvable with no booster | **Game:** the tray shows the new prices (was Extra Hole 90, Hammer 80, Unscrew 60), build r15, checked on the realme (`Docs/Stage1_TestChecklist.md`, round 6). **Backend setup script:** each booster has its own price (was 100 for all). Buying with coins comes in Phase 3 |
| 7 | **Real-money prices** (US dollar guide; the stores set local prices) | **Confirmed as drafted**, with these product ids for Google Play and the App Store | Coin packs give more coins per dollar as they grow (about 600 → 800 coins per $1); the starter pack is a strong once-only first offer | Nothing in the game yet: the Shop and real purchases come in Phase 3. The ids below are fixed now so the store products can be created with them |
| 8 | **Ads** | **The rules below go to your ad developer.** This project adds no ad code; Phase 3 adds the places where ads can be called | Follows the original brief: never in the middle of a level, never needed to finish a level, the puzzle is saved before any ad | Nothing in the game. Remote setting `ads_enabled` stays off until the ad developer's work is in |
| 9 | **3D artist for Maple and the clubhouse** | **Keep the code-made models** for now | No cost or delay, they match the game's toy look, and every animation already works. An artist's models can replace them later without code changes | Nothing. Revisit before launch if there is budget |

## 7. Real-money products

| Product | Product id | Price (US$) | Contents |
|---|---|---|---|
| Starter Pack (once only) | `starter_pack` | 1.99 | 1,500 coins, 3 of every booster, Golden Screw skin |
| Coins S | `coins_600` | 0.99 | 600 coins |
| Coins M | `coins_1800` | 2.99 | 1,800 coins |
| Coins L | `coins_4000` | 5.99 | 4,000 coins |
| Coins XL | `coins_9000` | 11.99 | 9,000 coins |
| Coins XXL | `coins_20000` | 24.99 | 20,000 coins |
| Remove Ads | `remove_ads` | 3.99 | No ads between levels, plus 500 coins. Rewarded ads stay available by choice |
| Handy Kit | `handy_kit` | 2.99 | 5 Undo, 5 Hint, 2 Extra Hole, 2 Hammer |
| Pro Toolbox | `pro_toolbox` | 6.99 | 15 Undo, 10 Hint, 5 Extra Hole, 5 Hammer, 5 Remove Screw |

Starter Pack and Remove Ads are one-time (non-consumable) products; the others are consumable. Restore Purchases (Phase 3) gives back the one-time ones.

## 8. Ad rules for the ad developer

- **Rewarded ads, always optional:** double a level's reward on Level Complete; one free booster, up to 5 a day; one free Undo or Extra Hole on "No Moves Left".
- **Short ads between levels:** only after a win, from level 20 on, at most one every 3 levels, never during a level, the tutorial or a window the player has to answer.
- **Remove Ads** ($3.99) turns off the ads between levels; rewarded ads stay available.
- **Fair play (brief, section 9):** save the exact puzzle state before any ad and restore it afterwards; no level ever needs an ad, a booster or a purchase.
- The game itself shows no ads and contains no ad SDK. In Phase 3 the game offers these calling points: Level Complete (after the reward), No Moves Left, a booster at 0, and the Shop.

## Still for you to do (not decisions)
- Tell your ad developer the rules in section 8.
- Create the products in section 7 in Google Play Console and App Store Connect (Phase 3, needs the developer accounts).
- Change anything above you disagree with before Phase 2 starts.
