# Screw Club – every backend feature in the upgrade brief (for the Backend Developer)

**The game contains no backend code**, and Phase 1 adds none. Each feature below has (or will get) a small connection point in `Scripts/Services/OnlineServices.cs` with a local stand-in, so the game works fully offline. The details of what is sent and received are in `Docs/BackendHandover.md`. Technology and hosting are the Backend Developer's choice.

| # | Feature | Why the game needs it | Phase | Connection point | Local stand-in now |
|---|---|---|---|---|---|
| 1 | **Server time** | Daily reward calendar, daily missions, free spin and chest timers must not be cheated by changing the phone clock | 3 | `IServerTime` | Phone clock |
| 2 | **Daily reward state** (7-day calendar, day reached, last claim) | Keep progress across devices and stop double claims | 3 | Part of cloud save + server time | On device |
| 3 | **Daily missions** (3 per day, progress, claimed) | Same day's missions for the player everywhere; reset at server midnight | 3 | Remote settings (mission list) + cloud save (progress) | Not built yet |
| 4 | **Lucky spin and star chest** (timers, prize table) | Prize odds and timers set from the server; no clock cheating | 3 | Remote settings + server time | Not built yet |
| 5 | **Purchases: receipt check** | Confirm each in-app purchase is real before giving coins or items | 3 | `IPurchaseVerifier` | Accepts all (test only) |
| 6 | **Restore Purchases** | Give back non-consumable items (starter pack, cosmetics) on a new phone | 3 | `IPurchaseVerifier` + account | Not built yet |
| 7 | **Player account** (silent sign-in, stable id) | Ties cloud save, purchases and leaderboards to one player | 2–3 | `IPlayerAccount` | Random id on device |
| 8 | **Cloud save** (whole save file, about 3 KB) | Keep levels, stars, coins, logs, boosters, clubhouse upgrades and skins when changing phone | 2–3 | `ICloudSave` | Off |
| 9 | **Remote settings** | Change prices (boosters, coin packs), rewards, mission lists, events and difficulty without an app update | 3 | `IRemoteSettings` | Built-in defaults |
| 10 | **Shop catalogue** (items, prices, sale flags) | Run sales and change packs from the server | 3 | Remote settings | Built-in list |
| 11 | **Leaderboards** (optional) | Weekly stars ranking, if wanted | 4 | `ILeaderboard` | Off |
| 12 | **Push notifications** (optional) | "Your daily reward is ready", "Chest is full" | 4 | Not built yet | – |
| 13 | **Analytics events** (optional) | Level start/win/fail, booster use, purchases, to tune difficulty | 4 | Not built yet | – |

**Not included on purpose:** ads, ad mediation, ad rewards and "Remove Ads". Your own developer is handling ads, so nothing in this project touches them.

**Clubhouse upgrades, skins and boosters** are stored in the same save file as everything else (save version 2), so cloud save (#8) covers them with no extra work.
