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
undo, extraHole, hammer, hint, extraTime (int, booster counts),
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
| When | When the Daily Reward window opens (Stage 3), so changing the phone clock cannot cheat |
| Call | `GetUtcNow(done(DateTime utcNow, bool fromServer))` |
| Expects back | Current UTC date and time |
| Local now | The phone's clock, with `fromServer = false` |

## 5. Purchase verification – `IPurchaseVerifier`
| | |
|---|---|
| When | After the app store confirms a purchase (Stage 3 shop), before the item is given |
| Sends | `{ProductId, Store ("GooglePlay" or "AppStore"), TransactionId, Payload (store receipt text)}` |
| Expects back | `true` if the receipt is genuine and not used before |
| Local now | Always `true`. **Placeholder purchases only, never use this for real payments** |

## 6. Remote settings – `IRemoteSettings`
| | |
|---|---|
| When | At start-up (`Fetch`), then read when needed |
| Expects back | Key/value pairs. Keys planned so far: `ads_enabled` (bool), `daily_reward_coins` (int), `booster_price_coins` (int) |
| Local now | Built-in default values |

Questions or changes to these formats are welcome. Nothing here is fixed until the Backend Developer agrees.
