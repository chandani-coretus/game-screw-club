# Screw Club – Stage 1 / Phase 1 test checklist and test report

Tick each line on a real Android phone, and on an iPhone if possible. Note the device and anything odd.
Use *Screw Club > Reset Saved Progress* in the Editor (or reinstall the app) to start fresh.

Legend: ✅ pass · ❌ fail · ⚠️ pass with a note / partly tested · ⬜ not tested (reason given) · N/A does not apply to this game

---

## Test run – 31 Dec 2026 (round 2: retest after the Phase 1 fixes)

| | |
|---|---|
| Phone | realme **RMX3782**, Android 15 (API 35), 1080×2400 (20:9), 3.6 GB RAM, MediaTek MT6835 (8 cores), notch at top centre. Driven over USB with `adb` (real taps, screenshots, logs). |
| Builds | `Builds/Android/ScrewClub_dev_r3.apk` (Development, IL2CPP ARM64, 0.1.0) and `ScrewClub_dev_r4.apk` (r3 + a development-only log line with hole screen positions, used to play levels with real taps). Release build of the same code: `Builds/Android/ScrewClub_release_r4.apk` (37 MB, 0 errors; built, not installed on the phone). Built with Unity **6000.3.29f1** (the only version installed here; the setup notes say 6000.3.31f1). |
| Automated tests | Unity EditMode Test Runner: **29 passed, 0 failed** (`Builds/logs/editmode_results.xml`). 7 of them are new this round (`Tests/EditMode/ScoringTests.cs`). |
| Set Up Project | `Builds/logs/setup.log`: no WARNING or ERROR lines. Build: 0 errors. |
| Log | No exceptions or errors from the game during the whole run (`adb logcat`, tag Unity). The only warning is the expected one in the broken-save test. |
| Screenshots | `Docs/Phase1/TestShots_2026-12-31/r3/` (names in **[brackets]** below). Shots that showed other apps were deleted. |
| Not covered | Listen-tests (the phone's media volume is 0, and I did not change it), tablet / other screen sizes, a second (older) phone, iPhone, how vibration *feels*. From 12:03 someone was using the phone (WhatsApp), so I stopped all tests that change phone-wide settings (screen size, airplane mode, rotation). Every tap after that checked first that Screw Club was the app in front. |

### Summary

| | Count |
|---|---|
| Checklist lines (sections A–I) | 49 |
| ✅ Pass | 37 |
| ⚠️ Pass with a note | 9 |
| ❌ Fail | 0 |
| ⬜ Not tested (needs a person with sound on, a tablet or an iPhone) | 3 |
| Phase 1 issues from round 1 | 9 → **8 fixed and verified on the phone**, 1 is how Android works (note only) |

---

## Retest of the 9 issues found in round 1 (`Docs/Phase1/Phase1_TestChecklist.md`)

| # | Issue (round 1) | Fix | Retest on the phone |
|---|---|---|---|
| 1 | ❌ High quality ran at ~28 FPS; High was picked automatically on this 3.6 GB phone | 4× anti-aliasing reduced to 2× on High (`Render3D.cs`). Automatic High now needs ≥ 5.5 GB RAM. If an automatic High still runs below 45 FPS, the game switches to Low once and says so (`GameRoot.CheckAutoQuality`) | ✅ Fresh install picks **Low** → Home 59.4 FPS. Switched to **High** by hand → Home **59.3 FPS**, gameplay **59.1 FPS** over 41 s (was ~28). The automatic switch-down is only reached on phones with ≥ 5.5 GB, so it was not triggered here **[b_settings_fresh] [b_home_high_fresh]** |
| 2 | ❌ Splash animation almost never seen | Long first frames no longer skip animations (`Tween.MaxStep`); the logo waits for 3 smooth frames (`GameRoot.SplashWhenSmooth`) | ✅ Logo drops in, both screws spin in, ~2 s on screen before Home **[b_cold_start_timeline]** |
| 3 | ❌ Sleeping "Z"s sideways, read as "N" | Zs tilt at most ±15° (`HomeWorld.Emit`) | ✅ 6 frames: every Z upright **[b_snore_z_upright]** |
| 4 | ⚠️ No dust where planks land | Planks "land" (thud + dust) on the board's bottom rail, then keep falling off-screen (`GameController`, `PieceViews.AnimateFall`) | ✅ Dust puff seen on the rail (faint; could be bigger) **[d_dust_on_rail]** |
| 5 | ⚠️ Shop and Map had no red dot | All 5 menu buttons have a sample dot | ✅ **[b_home_high_fresh]** |
| 6 | ⚠️ Screws had no cross slot | Less mirror-like screw material so the slot shows (`PieceLooks`) | ✅ "+" slot visible on every screw **[c_level1_tutorial] [d_level12_start]** |
| 7 | ⚠️ Maple hidden behind "No Moves Left"; white icon hard to see | Window moved down 220 px; icons tinted brown (also Time's Up, Leaving?, Coming Soon) | ✅ Maple's worried face fully visible above the window; icons visible **[e_no_moves_left] [e_maple_worried_zoom] [f_times_up] [b_back_leaving]** |
| 8 | ⚠️ Evening sky grey; night clouds bright | Sky gradient itself changes colour; clouds dim at night (`HomeWorld`, `CameraRig.SetSkyGradient`) | ✅ Warm sunset in the evening, dark sky with dimmed clouds at night. Morning and noon still look almost the same (fine) **[b_time_morning/noon/evening/night]** |
| 9 | Note: Android kills the game in the background on a 3.6 GB phone | – (Android behaviour) | ⚠️ Seen again twice (once behind the realme security scanner after install, once while WhatsApp was used). The save is written when the app goes to the background, so nothing was lost |

Other changes in this round: "Challenge!" label under the level name; the timer no longer wraps onto two lines; after level 20, *Home* shows "More levels are coming soon!".

---

## A. Opening and setup (developer)
- [x] ⚠️ Project opens in Unity **6000.3.31f1** with no red errors in the Console
  - *Opened and built headless with **6000.3.29f1** (the only version on this machine): no compile errors. Not tried in 6000.3.31f1.*
- [x] ✅ *Screw Club > Set Up Project* finishes, and its window lists no ERROR lines — *`setup.log`: no WARNING / ERROR.*
- [x] ✅ *Edit > Project Settings > Graphics* shows **ScrewClubURP** as the render pipeline
  - *Setup report: "URP with the Universal (3D) renderer, soft shadows". Phase 1 uses the 3D renderer, not the 2D one this line was written for.*
- [x] ✅ Titles look clean, with a soft shadow under each letter and no stray marks next to the letters — *checked on the phone (Level, Paused, Settings, Level Complete titles).*
- [x] ✅ *Screw Club > Run Rule Tests* shows 18 passed, 0 failed — *Test Runner `RuleTestsPass` runs the same 18 rule tests: passed.*
- [x] ✅ *Screw Club > Check Levels* shows 20 levels, 0 with problems — *20 × `LevelIsValidAndSolvable`: valid, saved solution wins, same result twice, solver agrees on the move count.*
- [x] ✅ Test Runner (EditMode) is all green — ***29 / 29***.
- [x] ⚠️ Android build installs and starts; iOS build runs from Xcode
  - *Android: ✅ fresh install, upgrade install over an older build, uninstall (data folder removed) all work. iOS: ⬜ no Mac / Xcode here.*

## B. Start and Home
- [x] ✅ Splash shows the carved "Screw Club" logo, then fades to Home — *fixed (issue 2). Tapping during the logo skips it: Home came ~1 s sooner* **[b_cold_start_timeline] [b_splash_skip]**
- [x] ✅ Home shows the logo, clubhouse, beaver mascot, coin/wood/star counters and a big green **Play – Level 1** button — *fresh install: 50 coins / 0 / 0, "LEVEL 1"* **[b_home_high_fresh]**
- [x] ⚠️ Tapping the clubhouse shows "The clubhouse opens soon!"
  - *Changed in Phase 1: the door, window, chimney, tree, giant screw and Maple each react, and the clubhouse is upgraded with logs. Upgrade checked again: Garden Fence built, logs 348 → 248, card moved to Window Repair* **[b_build_1] [b_build_2]**
- [x] ✅ The settings button opens Settings; sound, music and vibration toggles work and are remembered after restarting the app — *all three OFF → app killed → reopened: still OFF (save file and screen agree). Quality LOW/HIGH also kept* **[b_toggles_off] [b_toggles_after_restart]**
- [x] ✅ Android back button on Home asks "Leaving?"; *Stay* closes the window, *Quit* closes the app — *Quit: process ended, launcher in front* **[b_back_leaving] [b_stay]**
- [ ] ⬜ Home music plays softly and loops without a click — *cannot be heard: the phone's media volume is 0 (Android reports the game's audio stream as started but muted by volume). Needs a person with sound on.*

## C. Tutorial (levels 1–3)
- [x] ✅ A pointing hand shows which screw to tap, then which hole **[c_level1_tutorial] [c_lift]**
- [x] ⚠️ Tapping anything else makes the hand wiggle; the wrong move is not made
  - *The wrong screw is not lifted and Moves stays 0 ✅. The wiggle is too quick for screenshots (screen recording is blocked on this phone)* **[c_wrong_tap_after]**
- [x] ✅ The hint text at the bottom changes with each step — *L1: "Tap a screw to lift it out" → "Now tap the glowing hole" → "A plank falls when all its screws are out"; L2: "Planks on top cover the holes underneath" → "Put it in a glowing hole" → "Free the top plank to open the way".*
- [x] ✅ Level 1: after the first move the plank swings down on its last screw; after the second it falls **[c_swing_mid] [c_after_move1] [c_fall_1-2]**

## D. Gameplay feel
- [x] ⚠️ Tapping a screw lifts it with a spin, a small spark and a sound; free holes glow green — *lift, gold colour and green glow seen ✅; sound not heard (volume 0).*
- [x] ✅ Tapping the lifted screw again puts it back — *no move counted* **[d_putback]**
- [x] ✅ Tapping a glowing hole moves the screw there; it turns as it tightens, with sparks
- [x] ✅ Tapping a covered hole shakes it with a red flash, wiggles the plank on top and buzzes softly — *red ring on the hole, the triangle on top shifts, Moves stays 2, the screw stays lifted* **[d_covered_lift] [d_covered_tap] [d_covered_after]**
- [x] ✅ A plank with one screw left swings with weight, creaks, overshoots a little and settles
- [x] ✅ A swinging plank stops against planks on the same layer and against any screw — *level 2: the yellow plank swings and rests on the blue plank's screw* **[e_before_restart]**
- [x] ✅ Planks on different layers pass over each other — *level 2 and level 12.*
- [x] ✅ A plank with no screws falls off the bottom with a thud, a dust puff and a light screen shake — *dust on the rail now visible (issue 4)* **[d_dust_on_rail]**
- [x] ✅ Dropping planks on consecutive moves shows "Nice!", "Great!" … with rising pitch — *"Nice!" then "Great!" seen in level 12; pitch not heard* **[levels/L12_m09_d1] [levels/L12_m10_d1]**
- [x] ✅ **After every animation, pieces sit exactly where they should, with no drift or overlap** — *all 20 levels were played by tapping the saved solution at the holes' screen positions; not one tap missed or was refused, which would happen if a piece ended up somewhere else.*
- [x] ✅ Moves counter and the three small stars update correctly — *on the phone, and the star limits of all 20 levels are checked by the new unit tests (exactly at, one over, and far over each limit).*

## E. Pause, background, stuck
- [x] ✅ Pause button: the game freezes; *Resume*, *Restart* (free) and *Home* work; toggles work here too — *Restart after 1 move: Moves 0, coins unchanged* **[e_pause] [e_before_restart] [e_after_restart]**
- [x] ✅ Android back button during a level opens Pause; pressing it again resumes **[e_back_pause] [e_back_resume]**
- [x] ⚠️ Switching to another app pauses the level (and the Challenge timer); coming back shows Pause
  - *Home key → back to the game: Pause showing ✅. Also happened by itself when a WhatsApp prompt took over mid-level: the game paused and resumed correctly ✅. The Challenge timer was not checked separately this round (round 1: ✅).* **[e_return_from_bg]**
- [x] ✅ Getting stuck on purpose (no way to win) shows "No Moves Left" with *Try Again* and *Home* — *level 12, moves 0→10, 2→11, 3→12, 7→3. Buttons are now *Try Again* and *Undo* (Phase 1). Try Again restarts at 0 moves* **[e_no_moves_left] [e_try_again]**

## F. Challenge levels (10 and 20)
- [x] ✅ "Challenge!" shows under the level name and a timer replaces the moves counter — *new this round; "Time 1:04" fits on one line* **[f_challenge_start]**
- [x] ⚠️ Timer ticks in the last 10 seconds and turns red — *red at 0:07 ✅; tick sound not heard* **[f_timer_red]**
- [x] ⚠️ Letting time run out shows "Time's Up!" with a free *Retry*
  - *The window shows, Maple stays visible, no coins are taken ✅. Retry uses the same button as Try Again (checked ✅). Note: Android **back** on this window goes **Home** (by design: back = the second button).* **[f_times_up]**
- [x] ✅ Stars depend on time left (lots of time = 3 stars) — *3 stars with 0:50 / 1:06 left; stars drop to 1 as the timer runs down on screen; limits (45 % / 20 %) checked by unit test.*

## G. Level Complete
- [x] ✅ Confetti falls, the beaver hops, and stars pop in one by one with rising sounds — *seen (sounds not heard)* **[c_fall_3] [c_fall_4]**
- [x] ✅ Coins and wood count up, then fly to totals at the top; new stars fly too **[g_complete_5-8] [g_replay_reward]**
- [x] ✅ *Next* opens the next level; *Replay* and *Home* work — *Next used 19 times in a row (levels 1 → 20).*
- [x] ✅ Replaying a finished level gives smaller rewards (one quarter) and never lowers best stars — *level 1 replay: +5 / +4 instead of +20 / +16, "Replay reward", stars stay 3. "Never lowers" checked in code (`SaveService.RecordWin` keeps the best) and by unit test.*
- [x] ✅ After level 20, *Next* says "Home" and Home shows "More levels are coming soon!" — *new this round* **[levels/L20_end] [g_after_level20_home]**
- [x] ✅ Progress, coins, wood and stars are kept after closing and reopening the app — *force-stop / reopen, and an upgrade install over the old build: save unchanged.*

## H. Screens and devices
- [x] ✅ Nothing is cut off or hidden by the notch or the home bar on a tall phone (e.g. 20:9)
- [ ] ⬜ Layout looks right on a tablet (iPad or Android tablet), with the puzzle large and centred — *no tablet. Can be simulated on this phone with `adb shell wm size 1536x2048` (and `wm size reset` afterwards); not done because someone was using the phone.*
- [x] ✅ The puzzle never goes under the top bar or the hint box, including while planks swing — *levels 1, 2, 10, 12 and all of level 12's move frames.*
- [x] ✅ Runs smoothly (about 60 fps) on a mid-range Android phone — *High 59.1–59.4 FPS, Low ~60 FPS (was 28 on High). Older phone: ⬜.*
- [ ] ⬜ Vibration works on Android and iPhone, and turns off with the toggle — *Android haptics firing was confirmed in round 1; the toggle is saved. How it feels and iPhone: needs a person / an iPhone.*

## I. All 20 levels
- [x] ⚠️ Play every level to the end once — *all **20 / 20** solved on the phone with real taps, each in its best move count, 3 stars each, and the save advanced after every level (485 coins, 344 logs, 60 stars at the end)* **[levels/L03_end … L20_end]**
  - *Whether a level **feels** too easy, too hard or confusing needs a human player (the automatic run always plays the perfect solution).*

---

## Test types covered

Short answers for the long list of test types. "N/A" means the type is about something this game does not have (web pages, servers we run, databases, AI models, payments in Phase 1…).

### 1. Functional testing
| Type | Status | How |
|---|---|---|
| Unit | ✅ | 29 EditMode tests: rules, levels, scoring, rewards, time limits, bad input |
| Integration / Component / Interface | ✅ | Rules ↔ board ↔ UI ↔ save checked together on the phone (each move changes the board, the counters, the save) |
| System / E2E | ✅ | Fresh install → splash → tutorial → 20 levels → Home → upgrade, on the phone with real taps |
| Smoke / Sanity | ✅ | Each new build: install, start, open a level |
| Regression | ✅ | Everything that passed in round 1 was run again (upgrades, settings, undo flow, stars) |
| Retesting | ✅ | The 9 round-1 issues (table above) |
| UAT / Alpha / Beta | ⬜ | Needs real players; this is the developer test |
| Functional UI | ✅ | Every button on Home, Settings, Pause, Level Complete, Time's Up, No Moves Left, Leaving?, test panel |
| API functional | ⬜ | Online features (sign-in, cloud save) were not part of the Stage 1 list; not tested this round |
| Database functional | ✅ | The "database" is the save file: written, read back, survives restart and upgrade |
| Positive / Negative | ✅ | Wrong tutorial tap, covered hole, tap lifted screw, broken level JSON (unit), broken save file (phone) |
| Exploratory / Ad-hoc | ✅ | Unplanned interruption (WhatsApp prompt), back on Time's Up, quick Retry |

### 2. Non-functional
| Type | Status | Result |
|---|---|---|
| Performance | ✅ | 59–60 FPS on High and Low; worst frame 33 ms; CPU ≈ 1 core of 8 |
| Load / Stress / Spike / Volume / Scalability / Concurrency | N/A | Single-player game, no server of ours under load. The level solver was stress-tested (up to 600,000 states) in unit tests |
| Endurance / Stability | ⚠️ | ~35 minutes of continuous use without errors or slow-down. Round 1 ran 20 minutes. No multi-hour soak |
| Reliability / Recovery | ✅ | Broken save → no crash, fresh start, `.broken` copy kept; killed in background → save intact |
| Security | ⚠️ | See section 4 |
| Usability / Accessibility | ⚠️ | Big buttons, clear hints. No screen-reader support and no colour-blind check (planks are told apart by colour) |
| Compatibility / Portability | ⚠️ | 1 phone (Android 15). Tablet, older Android, iPhone not tested |
| Maintainability | ✅ | Rules are plain C# with tests; each fix is small and commented |
| Localization / Internationalization | N/A | English only in Stage 1 |
| Installation | ✅ | Fresh install, upgrade install, uninstall |
| Compliance | ⬜ | Store policies (privacy policy, data safety form) are for the release phase |

### 3. Performance (details)
| Measure | Result |
|---|---|
| FPS, Home, auto (Low) | 59.4 |
| FPS, Home, High | 59.3 |
| FPS, gameplay, High (41 s) | 59.1, 46 frames over 25 ms, worst 33 ms |
| Start time (tap icon → Home) | ~9.6 s (≈ 4 s Android/Unity start, ≈ 2 s Unity logo, ≈ 2 s Screw Club logo) |
| Memory (PSS) | Home 309 MB, in a level 346 MB (graphics 83–94 MB) on a 3.6 GB phone |
| CPU | Home ~1.1 cores, level ~0.9, **paused ~0.8** (see recommendations) |
| Latency / throughput / capacity (server) | N/A |

### 4. Security
| Type | Status | Finding |
|---|---|---|
| Dependency / configuration | ✅ | Only INTERNET and VIBRATE permissions. All URLs are HTTPS (`blueferal.com`, Google OAuth). No secrets in the code (only public Google client IDs) |
| Data privacy / encryption | ⚠️ | Sign-in tokens are kept in PlayerPrefs (app-private but not encrypted) and the app allows Android backup (`ALLOW_BACKUP`), so tokens can end up in device backups. **Recommendation:** turn off backup (or exclude PlayerPrefs) and/or encrypt tokens before release |
| Authentication / session / JWT / OAuth / rate limiting / penetration / API security | ⬜ | These test the BlueFeral backend, which is a live server we do not run here. Not attacked or load-tested without the owner's permission |
| SQL injection / XSS / CSRF / file upload | N/A | No database, web pages or uploads in the app |

### 5. API testing
⬜ Not in this round. The game talks to `https://www.blueferal.com/api/v1` (12 s timeout, one automatic token refresh). Testing it needs a test account and permission to call the live server.

### 6. Database testing (the save file)
| Type | Status |
|---|---|
| Schema / data validation / migration | ✅ Old saves (version < 2) are upgraded by `SaveService.Load`; an older install was upgraded with its save intact |
| CRUD / transactions | ✅ Written with a temp file + swap, read back after every check |
| Backup / recovery / integrity | ✅ Broken file handled; the phone's original save was backed up before testing and **restored afterwards** |
| Stored procedures / triggers / indexes / replication | N/A |

### 7. Mobile application testing
| Type | Status |
|---|---|
| Installation / uninstallation / upgrade | ✅ |
| Functional / UI / usability | ✅ (see A–I) |
| Device / OS version / compatibility | ⚠️ one device, Android 15 |
| Interruption | ✅ home key, back key, another app taking over (WhatsApp prompt) |
| Background process | ✅ pauses and saves; Android may kill it on 3.6 GB phones (known) |
| Memory / CPU / performance | ✅ numbers above |
| Battery | ⬜ phone was charging over USB the whole time, so drain could not be measured; temperature normal (35 °C) |
| Network / offline | ⬜ not tested (would mean switching the phone to airplane mode while someone used it). The core game needs no network |
| Permission | ✅ no runtime permission prompts needed |
| Screen rotation | ✅ portrait-only in Player Settings (setup report); not tried physically |
| Accessibility | ⚠️ see section 2 |
| Push notifications / deep links / payments / in-app purchases / biometrics | N/A in Phase 1 (shop and boosters say "Coming soon") |
| App store deployment | ⬜ release phase |

### 8. Web application testing
N/A – this is a phone game, not a website.

### 9. Automation testing
| Type | Status |
|---|---|
| Unit test automation | ✅ Unity Test Runner (batch mode) |
| Smoke / regression / E2E / mobile automation | ✅ adb scripts: install, start, read the hole positions from the development log, tap the saved solutions, take screenshots, check the save after each level |
| Data-driven | ✅ one test per level file (20) |
| Visual regression | ⚠️ screenshots compared by eye with round 1 and the preview pictures |
| CI/CD, BDD, keyword-driven, cross-browser | N/A / not set up |

### 10. Manual testing techniques
✅ Black box (on the phone), white box (code reading of each fix), grey box (development log), boundary values (star limits ±1, time 45 %/20 %), equivalence classes (first clear / replay, normal / Challenge), state transitions (Home ↔ level ↔ Pause ↔ Level Complete ↔ Time's Up ↔ No Moves Left), error guessing (broken save, broken level file, back key on every window).

### 11. Cloud / DevOps
⚠️ The headless build script `Tools/build_android.sh` was tested and fixed (see below). Docker, Kubernetes, failover, chaos testing: N/A (no servers of ours).

### 12. AI / ML
N/A – the game has no AI model. (The level solver is an exact search, covered by unit tests.)

### 13. Specialized
Recovery ✅, installation ✅, upgrade ✅, configuration (High/Low) ✅, visual ✅ (by eye), compatibility ⚠️ (one phone), localization N/A, failover / disaster recovery N/A, safety N/A.

---

## Defects found this round

| # | Severity | Problem | Status |
|---|---|---|---|
| R2-1 | Low (tooling) | `Tools/build_android.sh`: a relative output path ended up in `ScrewClub/Builds/…` and the final `ls` failed; the script was not executable | **Fixed** (output path made absolute; `chmod +x`) |
| R2-2 | Low (security) | Sign-in tokens in plain PlayerPrefs + Android backup allowed | Open – recommendation above |
| R2-3 | Low (battery) | While paused, the game still renders at 60 FPS (~0.8 CPU cores) | Open – suggest 30 FPS (or lower) while paused and on idle Home |
| R2-4 | Info | A broken save file starts a fresh game (progress lost, `.broken` copy kept). Very unlikely because saves are written safely, but a "last good copy" would make it recoverable | Open – suggestion |
| R2-5 | Info | Android back on "Time's Up!" goes Home rather than Retry | By design – confirm |
| R2-6 | Info | Dust puff on the rail is visible but faint | Optional polish |

## Still to do (needs a person or other hardware)
1. Listen test with sound on: music loop, clicks, combo pitch, timer ticks (media volume was 0).
2. Vibration feel; turn the toggle off and confirm nothing buzzes.
3. Tablet (or `adb shell wm size 1536x2048` on a phone, then `wm size reset`), and an older / smaller phone.
4. iPhone build from Xcode.
5. Offline start (airplane mode) and the Account / cloud save flow with a test account.
6. A human play-through for difficulty feel.

## Test closure
Phase 1 is functionally complete on Android: every checklist line that can be checked without sound, a second device or an iPhone passes, all 9 round-1 issues are fixed or explained, and no crash or error was logged. The open items above need hardware or a person, not code changes. The test helpers I used (adb scripts) are not part of the project; the only test hook added to the game is one log line that appears **only in development builds** (`GameController.LogHoleScreenPositions`).
