# Screw Club – connection points for the Backend Developer (draft, Stage 1)

**The game contains no backend.** No server, database, login, addresses or keys exist in the project. Everything is saved on the device, and the game is fully playable offline.
Each future online feature has a **connection point**: a small C# interface with a local sample version. When the backend is ready, a Unity developer writes a real version of the interface and switches it in **one place**:

```
ScrewClub/Assets/ScrewClub/Scripts/Services/OnlineServices.cs
  OnlineServices.Account        = new LocalPlayerAccount();     // replace with a real implementation
  OnlineServices.CloudSave      = new LocalCloudSave();
  OnlineServices.Leaderboard    = new LocalLeaderboard();
  OnlineServices.ServerTime     = new LocalServerTime();
  OnlineServices.Purchases      = new LocalPurchaseVerifier();
  OnlineServices.RemoteSettings = new LocalRemoteSettings();
```

All calls are **asynchronous with a callback**, so the game never waits on the network. If a call fails or there is no internet, the game carries on with local data.
How the backend is built (technology, hosting, security) is entirely the Backend Developer's decision. The data below is what the game sends and expects.

> **Stage 1 status:** the connection points exist, but gameplay does not call them yet. The "When the game calls it" column describes the plan for Stages 2–3. This document will be updated when those stages are delivered.

## 1. Player account – `IPlayerAccount`
| | |
|---|---|
| When | At start-up (silent, no login screen required) |
| Call | `SignIn(done(bool ok))` |
| Expects back | `PlayerId` (stable unique text id), `DisplayName` (text shown on leaderboards) |
| Local now | Random id saved on the device (`local-xxxxxxxxxxxx`), name "Club Member" |

## 2. Cloud save – `ICloudSave`
| | |
|---|---|
| When | Upload after each finished level and when the app goes to the background; download at start-up |
| Sends | `Upload(saveJson, savedAtUnix)`: the full save file as JSON text (format below) and the time it was saved (Unix seconds, UTC) |
| Expects back | Upload: `ok` true/false. Download: newest `saveJson` (or null if none) and its `savedAtUnix` |
| Conflict rule (game side) | If the cloud copy is newer than the device copy, the game asks the player which one to keep |
| Local now | Does nothing (`ok = false`, no cloud copy) |

Save file JSON (about 3 KB), field by field:
```
version (int), nextLevel (int), stars (int[300], 0-3 per level), bestMoves (int[300]),
coins (int), wood (int), levelsCompleted (int),
sound, music, vibration (bool),
undo, hint, extraHole, hammer, removeScrew (int, booster counts; removeScrew replaced extraTime, which is only read from old saves),
winStreak (int, new levels won in a row for the win-streak bonus; Phase 2),
noUndoWins (int), bestCombo (int), lastPlayDate (yyyy-MM-dd), playDayStreak (int), firstPlayDate (yyyy-MM-dd)
```
Stages 2–3 will add fields (owned skins, badges, club members); old saves stay readable.

## 3. Leaderboard – `ILeaderboard`
| | |
|---|---|
| When | After a level is finished (total stars); when a leaderboard screen opens (Stage 3) |
| Sends | `SubmitScore(board, score)`: board name, e.g. `"total_stars"`, and a whole number |
| Expects back | Submit: `ok`. `GetTop(board, count)`: list of `{PlayerId, DisplayName, Score, Rank}` |
| Local now | Five sample entries for testing screens |

## 4. Daily reward time check – `IServerTime`
| | |
|---|---|
| When | At start-up (Phase 3: `DayClock.Sync` in `Services/Wallet.cs`); the offset is used for the 7-day calendar, the free spin and the daily missions, so changing the phone clock cannot cheat. The game also never goes back to an earlier day than the latest one it has seen (`lastSeenDay` in the save) |
| Call | `GetUtcNow(done(DateTime utcNow, bool fromServer))` |
| Expects back | Current UTC date and time |
| Local now | The phone's clock, with `fromServer = false` |

## 5. Purchase verification – `IPurchaseVerifier`
| | |
|---|---|
| When | Phase 3: after the store reports a purchase and the game has given and saved it (`StoreService.SendReceipt`), only when the player is signed in |
| Sends | `{ProductId, Store ("GooglePlay" or "AppStore"), TransactionId, Payload}`. Payload: on Google Play the purchase token, on iOS the StoreKit 2 JWS (`jwsRepresentation`) |
| Expects back | `true` if the receipt is genuine and not used before |
| Now | With the Game Platform: `POST /iap/purchase/verify`. The answer is logged only: **it does not yet hold back or take back the contents** (the store's own confirmation is trusted, each transaction is given once). If you want the server's answer to decide, say so and we wire "give only after `true`" |
| Product ids | `starter_pack`, `coins_600`, `coins_1800`, `coins_4000`, `coins_9000`, `coins_20000`, `remove_ads`, `handy_kit`, `pro_toolbox` (decision 7). They must exist with the same ids in Play Console, App Store Connect and the server's catalog |

## 6. Remote settings – `IRemoteSettings`
| | |
|---|---|
| When | At start-up (`Fetch`), then read when needed |
| Expects back | Key/value pairs. Keys planned so far: `ads_enabled` (bool), `daily_reward_coins` (int). Booster prices are not a setting: each booster in the item catalog has its own price (Undo 40, Hint 60, Remove Screw 80, Extra Hole 100, Hammer 150 coins; `Tools/Backend/seed_screw_club.py`) |
| Local now | Built-in default values |

## 7. Delete account – `OnlineSync.DeleteOnlineAccount` (Phase 3, not wired)
| | |
|---|---|
| When | Settings > Account > Delete Account, after the player confirms |
| Now | The game signs out and deletes everything on the phone (save, purchase records, skins). **No request is sent**: we found no Game Platform address for deleting an account (`DELETE /api/v1/account` and `/account/me` answer 404, and the API description has none) |
| Needed | An address that deletes the player and their cloud save (Google Play and Apple both require in-app account deletion for games with accounts). Add the request in `OnlineSync.DeleteOnlineAccount` and call `done` when it answers |

Questions or changes to these formats are welcome. Nothing here is fixed until the Backend Developer agrees.
