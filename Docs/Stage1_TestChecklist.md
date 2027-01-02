# Screw Club – Stage 1 / Phase 1 test checklist and test report

Tick each line on a real Android phone, and on an iPhone if possible. Note the device and anything odd.
Use *Screw Club > Reset Saved Progress* in the Editor (or reinstall the app) to start fresh.

Legend: ✅ pass · ❌ fail · ⚠️ pass with a note / partly tested · ⬜ not tested (reason given) · N/A does not apply to this game

---

## Test run – 1 Jan 2027, round 6: Phase 1 close-out

This round closes the items that were still open from Phase 1. What could be done without a Mac, an iPhone, a real tablet or a human listener was done; the rest is listed at the end.

| | |
|---|---|
| Devices | **Android tablet emulator**, 4:3 portrait, 1536×2048, 320 dpi (Nexus 9 profile), Android 11, no Google account. realme **RMX3782** (Android 15) for the level 20 retest. The Redmi was not connected this round. |
| Builds | `ScrewClub_dev_r12.apk` = r11 + adaptive icon + level 20 colour (built 31 Dec, not tested then). **`ScrewClub_dev_r13.apk`** = the same game with x86_64 added so it also runs on the emulator (1 Jan). **`ScrewClub_dev_r14.apk`** = r13 rebuilt ARM64-only after the setup and build-script fixes below: its game code (`libil2cpp.so`, `libunity.so`, `global-metadata.dat`) is byte-identical to r13's ARM64 code, and r14 itself was then tested on the realme (see below). (It cannot run on the x86_64 emulator: the emulator's ARM translator stops in the Unity profiler thread of development builds, before any game code runs.) Built with Unity 6000.3.29f1, 0 errors. iOS: Xcode project exported with the new `Tools/export_ios.sh`. **`ScrewClub_dev_r15.apk`** (final, 1 Jan, after the decisions in `Docs/Phase1/Phase1_Decisions.md`) = r14 with the decided booster prices, 0 errors; tested on the realme (see below). |
| Automated tests | EditMode: **33 passed, 0 failed**. |
| Log | No exceptions or errors from the game on the emulator (20 levels, r13) or the realme (r13, r14 and r15). |
| Screenshots | `Docs/Phase1/TestShots_2026-12-31/r6/` (names in **[brackets]** with `r6/`). |
| Phone left as found | The realme's save was backed up before the tests and restored afterwards (byte-identical, checked with sha256). r15 stays installed in place of the 31 Dec build (r14 before it; the save was checked byte-identical again after r15). The phone was left on its launcher. The realme does not allow clearing app data over adb (`pm clear`: SecurityException), so the fresh start was made by deleting the save files. |

### What was tested in round 6

| Item (from "Still open") | Result |
|---|---|
| **Android adaptive icon** (known issue 9) | ✅ Wired in by Set Up Project (`setup.log`: "Android adaptive icon set (6 sizes)"). The APK has `mipmap-anydpi-v26/app_icon.xml` with a sky background and a plank-and-screw foreground. The foreground was checked pixel by pixel: **0 pixels** outside Android's always-visible 66/108 circle, so no launcher shape can cut the plank **[r6/adaptive_icon_shapes_from_apk]**. On the emulator's launcher the icon shows as a circle with the whole plank inside **[r6/adaptive_icon_on_launcher]**. Older Android versions keep the single square icon |
| **R4-3 colour blindness** (level 20) | ✅ Level 20's top plank is now **yellow** (tone 5) instead of purple; it lay exactly on a blue plank. Simulated colour blindness (Machado 2009, full strength, CIEDE2000; the same method gives the round 4 values 2.7 and 4.0): yellow on blue **61** (deuteranopia), **57** (protanopia), 45 (tritanopia), was 2.7 / 8.4 / 40 for purple on blue; yellow next to the red plank it touches: 21 / 31 / 26. On both the emulator and the realme the blue plank's rim now shows under the yellow one, the hint that something lies underneath **[r6/tablet4x3_level20_yellow_top_plank] [r6/realme_level20_yellow_top_plank]**. The colour is look only: the same 7-move solution won with 3 stars. The palette itself is unchanged (see "Still open") |
| **Real tablet** | ⚠️ (emulator) 4:3 tablet emulator: splash, Home (the whole island above the upgrade card, the R4-4 fix), levels 1–20 won with real taps and **Next**, each in its best move count with 3 stars. The save at the end matches the phones exactly: **480 coins, 340 logs, 60 stars**, best moves 2, 4, 4, 3, 4, 5, 5, 6, 7, 5, 7, 10, 6, 8, 7, 9, 7, 9, 8, 7. Memory 279 MB. Tutorial hand, Challenge timer and Level Complete fit the screen **[r6/tablet4x3_home] [r6/tablet4x3_level01_tutorial] [r6/tablet4x3_level01_complete] [r6/tablet4x3_level10_challenge] [r6/tablet4x3_level12] [r6/tablet4x3_level20_complete]**. An emulator uses a software GPU, so no frame rate was measured, and it is not a real tablet |
| **Sounds** | ⚠️ (measured) All 17 files measured again: peaks −1.1 to −8.2 dB, **no clipping**, every effect ends on a 0 sample (the R4-1 fix is intact), music loop seams 0.011 and 0.002 (inaudible). Nobody listened with the volume up; the sounds are placeholders that a sound designer replaces before launch |
| **Final build r14 on the realme** | ✅ Installed over the old build: save kept (523 coins, 374 logs, 60 stars, clubhouse complete); level 20 won with 3 stars, yellow top plank **[r6/realme_r14_level20_complete]**. **Fresh start** (save files deleted): 50 coins, LEVEL 1 **[r6/realme_r14_fresh_start_home]**; tutorial levels 1–3 won with real taps and *Next*, 3 stars each, 110 coins, 48 logs, Undo x3 **[r6/realme_r14_fresh_level03_complete]**. No exceptions or crashes in the log |
| **Build r15 on the realme** (booster prices) | ✅ Installed over r14: save kept (523 coins, 374 logs, 60 stars). Level 20's booster tray shows the decided prices for boosters at 0: **Undo 40, Hammer 150, Unscrew 80** (was Hammer 80, Unscrew 60); Hint x2 and Extra Hole x1 show their counts **[r6/realme_r15_level20_booster_prices]**. No exceptions in the log |
| **Unity version** | ✅ Decided: the project stays on **6000.3.29f1**, the version in `ProjectSettings/ProjectVersion.txt` and the one every build and all six test rounds used. README, `HowToOpen.md`, the Phase 1 checklist, Set Up Project's warning and `build_android.sh` now say 6000.3.29f1 instead of 6000.3.31f1 |
| **R2-5 Back on Time's Up** | ✅ Kept as designed: Android Back = the window's second button (Home), like No Moves Left. This window goes away with the timers in Phase 2 |
| **iPhone** | ⚠️ (export only) New `Tools/export_ios.sh` (`CIBuild.BuildIOS`) exports the Xcode project headless: **Succeeded, 0 errors**. The export has bundle id `com.blueferal.screwclub`, iPhone + iPad, the app icons, the Sign in with Apple entitlement (added by `IosPostBuild`), AuthenticationServices linked, and the native sign-in plugin `ScrewClubAuth.mm`. This proves the C# code and IL2CPP conversion work for iOS; compiling the Objective-C++, signing and running on an iPhone still need a Mac with Xcode |

### Found and fixed in round 6

| # | Severity | Problem | Status |
|---|---|---|---|
| R6-1 | Low (docs) | Set Up Project asked for **Android 7.0** (API 24) and **iOS 13**, and its report said so, but Unity 6.3 raises them to its lowest supported versions: the APKs have `minSdkVersion 25` (Android 7.1) and the project and Xcode export say iOS 15.0 | **Fixed** – Set Up Project now asks for API 25 and iOS 15.0, and its report and `HowToOpen.md` say "Android 7.1+, iOS 15+". The builds themselves do not change |
| R6-2 | Low (build) | The emulator build (`-emulator`) left x86_64 switched on in the saved Player Settings, so a later build from the Unity window would have been bigger than needed | **Fixed** – `CIBuild.BuildAndroid` switches back to ARM64 after an emulator build; `ProjectSettings.asset` is back to ARM64 only (checked after the r14 build). The switch-back itself first runs on the next emulator build |
| R6-3 | Info (repo) | Unity's native-build scratch folder `ScrewClub/.utmp/` is in git and changes on every build | `/.utmp/` added to `ScrewClub/.gitignore`. The files already in git still need `git rm -r --cached ScrewClub/.utmp` in the next commit |
| R6-4 | Info (docs) | `Docs/LevelPreviews/level_020.png` is from 30 Dec. The level checker draws planks in its own brown wood tones (not the game colours), so the top plank shows tone 4 brown instead of tone 5 brown | Open – redraw on Windows with `Tools/build_tools.ps1`, then `Tools/bin/LevelChecker.exe check ScrewClub/Assets/ScrewClub/Resources/Levels Docs --previews` (it needs Windows graphics libraries; Linux has none) |

---

## Test run – 31 Dec 2026, round 5: Phase 1 retest of the final build (r10) and two fixes (r11)

| | |
|---|---|
| Phone | Xiaomi **Redmi Note 9 Pro** (Android 12), driven over USB with `adb`, Wi-Fi on. Every tap checked first that Screw Club was the app in front (the notification shade was open once at the start; no tap was sent then). |
| Builds | Tested `ScrewClub_dev_r10.apk` first. **`ScrewClub_dev_r11.apk`** = r10 + R5-1 and R5-2 (final). Installed over r10: save kept. Built with Unity 6000.3.29f1, 0 errors. |
| Automated tests | EditMode: **33 passed, 0 failed** (after the r11 changes). |
| Log | No exceptions or errors from the game in either build. |
| Screenshots | `Docs/Phase1/TestShots_2026-12-31/r5/` (names in **[brackets]** with `r5/`): `l04_lift_r10`, `l04_lift_r11`, `l04_lift_zoom_r10_vs_r11`, `undo_right_after_move_r10`, `undo_right_after_move_r11`. |
| Phone left as found | The phone's save was backed up before testing and restored afterwards (byte-identical). An earlier session had left the phone's battery reporting "unplugged" (`dumpsys battery unplug`); it was reset to normal. |

### What was tested in round 5

| Area | Result |
|---|---|
| Fresh install (data cleared) | ✅ Splash: logo drops in, both screws spin in, then Home with 50 coins and **LEVEL 1** |
| Tutorial levels 1–3 | ✅ Hand, hint texts and green glowing holes as before. **Undo during the tutorial** (new check): the move is taken back, the hand and hint go back to step 1, Undo x3 → x2 |
| Level 4 onwards | ✅ No glowing holes when a screw is lifted (C4-1) – but see R5-1 |
| All 20 levels, fresh save, real taps | ✅ 20 / 20 won with **Next**, each in its best move count with 3 stars; 480 coins, 340 logs, 60 stars at the end (same totals as rounds 3–4) |
| All 20 levels again on r11 | ✅ 20 / 20 won, 3 stars each, no errors |
| Picking another screw while one is lifted | ✅ The first goes back, the second lifts |
| Android Back while a screw is lifted | ✅ Pause; Back again resumes with the screw still lifted |
| No Moves Left (level 12 dead end) → Undo | ✅ Window closes, moves 4 → 3, Undo x2 → x1, the window does not come back |
| Undo right after a move | ❌ on r10 (R5-2), ✅ on r11 |

### Found and fixed in round 5

| # | Severity | Problem | Status |
|---|---|---|---|
| R5-1 | **Medium (feel)** | Since free holes no longer glow from level 4 (C4-1), the lifted screw's gold colour is the only sign of which screw is picked up – and that gold (255, 214, 102) is almost the same colour as the **yellow** planks (255, 204, 72) and close to the **natural** planks (240, 172, 96). On level 4 the picked screw on the yellow plank was hard to see **[r5/l04_lift_r10] [r5/l04_lift_zoom_r10_vs_r11]** | **Fixed in r11** – a white ring now circles the hole of the picked screw on every level (gently pulsing, wider than the screw head, so it shows around it). White stands out on all six plank colours and on the board. It shows *which screw you picked*, not where it can go, so levels 4+ still give no hint. Levels 1–3 keep their green glow and hand. Checked on the phone on all 20 levels **[r5/l04_lift_r11]** (`HoleView.SetSelected`, `Board.ShowSelected`) |
| R5-2 | Low (flow) | Tapping **Undo right after a move**, while the screw was still flying or a plank still swinging or falling (up to about 2 s after every move), said **"Nothing to undo yet"** even though there was a move, and the tap was lost **[r5/undo_right_after_move_r10]** | **Fixed in r11** – the Undo now happens as soon as the pieces stop (`GameController.RequestUndo`). Checked on the phone: Undo 0.15 s after a move → no message, the move is taken back when the plank stops, one Undo used; two quick taps → one Undo; a screw tapped while the Undo waits is ignored; Undo right after the **winning** move → the win stands and no Undo is used; Undo with no move made still says "Nothing to undo yet" **[r5/undo_right_after_move_r11]** |

---

## Test run – 31 Dec 2026, round 4: second phone, and the items that were partly tested or not tested

| | |
|---|---|
| Phone | Xiaomi **Redmi Note 9 Pro** (curtana), Android 12 (API 31), 1080×2400 (20:9), 3.6 GB RAM, Snapdragon 720G (2020, older and slower than the realme). Driven over USB with `adb`. Wi-Fi and mobile data were **off** until 14:12, so most of this round also ran offline. Someone switched Wi-Fi on at 14:12 and was handling the phone: every tap checked first that Screw Club was the app in front (one tap was skipped because the control centre was open). |
| Builds | `ScrewClub_dev_r6.apk` = r5 + the save fix R3-1. `ScrewClub_dev_r7.apk` = r6 + sound fix R4-1. `ScrewClub_dev_r8.apk` = r7 + *Next* fix R4-2. `ScrewClub_dev_r9.apk` = r8 + the freeze fix R4-6 and the tablet Home fix R4-4. **`ScrewClub_dev_r10.apk`** = r9 + no hole glow after level 3 (your request, C4-1) (final). Each installed over the last one: save kept. Built with Unity 6000.3.29f1, 0 errors. |
| Automated tests | EditMode: **33 passed, 0 failed** – new: which level *Next* opens (R4-2) and three tests for the new stuck check (R4-6), including 874 random-play positions compared with the old check. |
| Log | No exceptions or errors from the game. When offline, calls to the BlueFeral server failed quietly ("could not resolve host"), with no crash, hang or message. |
| Screenshots | `Docs/Phase1/TestShots_2026-12-31/redmi/` (names in **[brackets]** with `redmi/`). |

### What changed in round 4

| Line | Before | Now | How it was checked |
|---|---|---|---|
| B. Clubhouse tap | ⚠️ (line out of date) | ✅ | Door creaks, chimney puffs, Maple waves (each with its sound; Maple also with a light haptic). *Build* spent 100 logs (340 → 240), built the Garden Fence, card moved to Window Repair **[redmi/b_r6_tap_door] [redmi/b_r6_build_done]** |
| E. Background pauses the Challenge timer | ⚠️ (timer not read) | ✅ | Level 20: timer 1:00 → Home key → 10 s away → back: **0:59** and Pause showing (the 1 s passed before the app left the screen; 10 s of running time would have shown 0:50) **[redmi/e_r6_before_bg] [redmi/e_r6_after_bg_10s]** |
| F. Ticks in the last 10 s | ⚠️ (not heard) | ✅ | Phone log: exactly 10 `sfx_tick`, one per second (pitch 1.00, the last 3 at 1.25), then `sfx_time_up` and a strong vibration. Timer red at 0:08 **[redmi/f_r6_timer_red]**. Android shows the game's audio track playing with 0 underruns. The phone's media volume is 0, so nobody listened |
| F. Time's Up → free Retry | ⚠️ | ✅ | Retry: timer back to 1:25, 3 stars, coins unchanged (480) **[redmi/f_r6_times_up] [redmi/f_r6_after_retry]**. Back on this window still goes Home (R2-5, by design, waiting for your OK) |
| H. Tablet layout | ⬜ | ✅ (simulated) | Phone switched to tablet screens with `wm size` (then reset): **1536×2048** (4:3, iPad shape) and **1200×1920** (16:10, Android tablet). Home, level, Pause and Level Complete all fit, centred, nothing under the bars. Level 20 was played to the end with taps at the tablet positions: every tap landed. Live switch back to the phone size: the game re-laid itself out **[redmi/h_tablet_4x3_home/level20/pause/complete] [redmi/h_tablet_16x10_home/level20] [redmi/h_live_resize_back_to_phone]**. Found R4-4 (card over the island on 4:3), fixed in r9 **[redmi/h_tablet_4x3_home_r9]**. A real tablet was not used |
| H. Older phone, ~60 FPS | ⬜ | ✅ | Redmi (Low, picked automatically): gameplay **59.8 FPS** (1 frame over 25 ms in 10 s), paused **29.9 FPS** |
| H. Vibration | ⚠️ | ⚠️ (Android ✅ on both phones) | Android's vibration history shows Screw Club at the same moment as every game haptic (12 ms light, 40 ms strong). Vibration OFF: 0 vibrations while sounds still play. iPhone still not tested |
| R2-3 30 FPS while paused | not measured | ✅ | 29.9 FPS and ~0.5 CPU core while paused, back to ~60 FPS after Resume |
| R2-4 save backup | not run on a phone | ✅ | Main save broken on purpose → *"save restored from the backup copy"*, progress kept (480 coins, 340 logs, 60 stars, level 20) **[redmi/r6_save_restored_home]**. Main save deleted → restored too. The backup stays good after the next save |
| R2-6 bigger dust | not seen | ✅ | Dust puff clearly visible on the rail **[redmi/d_dust_on_rail_r5]** |
| Combo pitch | not heard | ✅ | Level 12: `sfx_combo` pitch 1.00 ("Nice!") then 1.09 ("Great!"); star sounds 1.00 → 1.12 → 1.24 |
| Rotation | not tried | ✅ | Auto-rotate off and the screen forced to landscape (both ways) and upside down: the game stayed portrait 1080×2400. Phone settings restored |
| Offline | ⬜ | ✅ | No network at all (Wi-Fi and mobile data off): start, levels, Challenge, saves, backup restore and Build all worked. Wi-Fi switched on mid-session: no change |
| R4-6 freeze (found this round) | 1.7 s freeze, level 12, second pass (r8) | ✅ fixed in r9 | r9 soak, second pass: level 12 won at **59.3 FPS**, worst frame **34 ms** (r8: 1,688 ms), memory **323 MB** (r8: 404 MB); 32 of 32 levels won |
| Hole glow after level 3 (your request) | free holes glowed on every level | ✅ changed in r10 | From level 4 on, lifting a screw shows no glowing holes; the tutorial levels 1–3 keep the glow and the hand, because their hints say "tap the glowing hole". Level 4: no ring on any hole **[redmi/l04_glow_r10_before] [redmi/l04_glow_r10_lifted]**; level 2: the target hole glows **[redmi/l02_glow_r10_lifted]** |



| | |
|---|---|
| Phone | realme **RMX3782**, Android 15 (API 35), 1080×2400 (20:9), 3.6 GB RAM, MediaTek MT6835 (8 cores), notch at top centre. Driven over USB with `adb` (real taps, screenshots, logs). |
| Builds | `Builds/Android/ScrewClub_dev_r3.apk` (Development, IL2CPP ARM64, 0.1.0) and `ScrewClub_dev_r4.apk` (r3 + a development-only log line with hole screen positions, used to play levels with real taps). Release build of the same code: `Builds/Android/ScrewClub_release_r4.apk` (37 MB, 0 errors; built, not installed on the phone). **Round 3:** `ScrewClub_dev_r5.apk` = r4 + the fixes for R2-2, R2-3, R2-4, R2-6 + development-only logs for sounds, music, haptics and the tutorial hand (so the phone can prove they fire without anyone listening). Installed over r4: save kept. Built with Unity **6000.3.29f1** (the only version installed here; the setup notes say 6000.3.31f1). |
| Automated tests | Unity EditMode Test Runner: **29 passed, 0 failed** (run again after the round 3 changes) (`Builds/logs/editmode_results.xml`). 7 of them are new this round (`Tests/EditMode/ScoringTests.cs`). |
| Set Up Project | `Builds/logs/setup.log`: no WARNING or ERROR lines. Build: 0 errors. |
| Log | No exceptions or errors from the game during the whole run (`adb logcat`, tag Unity). The only warning is the expected one in the broken-save test. |
| Screenshots | `Docs/Phase1/TestShots_2026-12-31/r3/` (names in **[brackets]** below). Shots that showed other apps were deleted. |
| Not covered | Listen-tests (the phone's media volume is 0, and I did not change it), tablet / other screen sizes, a second (older) phone, iPhone, how vibration *feels*. From 12:03 someone was using the phone (WhatsApp), so I stopped all tests that change phone-wide settings (screen size, airplane mode, rotation). Every tap after that checked first that Screw Club was the app in front. In round 3 a real phone call came in during the test; the game paused correctly, a screenshot that showed the call was deleted at once, and phone testing was stopped at your request. |

### Summary (after round 4)

| | Round 3 | **Round 4** |
|---|---|---|
| Checklist lines (sections A–I) | 49 | 49 |
| ✅ Pass | 40 | **45** |
| ⚠️ Pass with a note | 8 | **4** – all need something we don't have here: Unity 6000.3.31f1, a Mac + iPhone (2 lines), a human player |
| ❌ Fail | 0 | 0 |
| ⬜ Not tested | 1 (tablet) | **0** |
| Phase 1 issues from round 1 | 9 → 8 fixed and verified, 1 note | unchanged |
| Defects from rounds 2–4 | R2-1 … R2-6 | R2-1 … R2-6 fixed or explained and **verified on a phone**; R3-1, R4-1, R4-2, R4-4, **R4-6 (1.7 s freeze)** found and fixed; R4-3 (colour-blind look-alike colours) open for your decision |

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
- [x] ✅ Project opens in Unity **6000.3.29f1** with no red errors in the Console
  - *Opened and built headless with 6000.3.29f1: no compile errors. Round 6: the project is kept on 6000.3.29f1 (its `ProjectVersion.txt`, and the version of every build and test); the docs that said 6000.3.31f1 were corrected.*
- [x] ✅ *Screw Club > Set Up Project* finishes, and its window lists no ERROR lines — *`setup.log`: no WARNING / ERROR.*
- [x] ✅ *Edit > Project Settings > Graphics* shows **ScrewClubURP** as the render pipeline
  - *Setup report: "URP with the Universal (3D) renderer, soft shadows". Phase 1 uses the 3D renderer, not the 2D one this line was written for.*
- [x] ✅ Titles look clean, with a soft shadow under each letter and no stray marks next to the letters — *checked on the phone (Level, Paused, Settings, Level Complete titles).*
- [x] ✅ *Screw Club > Run Rule Tests* shows 18 passed, 0 failed — *Test Runner `RuleTestsPass` runs the same 18 rule tests: passed.*
- [x] ✅ *Screw Club > Check Levels* shows 20 levels, 0 with problems — *20 × `LevelIsValidAndSolvable`: valid, saved solution wins, same result twice, solver agrees on the move count.*
- [x] ✅ Test Runner (EditMode) is all green — ***29 / 29***.
- [x] ⚠️ Android build installs and starts; iOS build runs from Xcode
  - *Android: ✅ fresh install, upgrade install over an older build, uninstall (data folder removed) all work. iOS: ⚠️ round 6: the Xcode project exports headless with 0 errors (`Tools/export_ios.sh`), with the Sign in with Apple entitlement and the native plugin; building and running it needs a Mac with Xcode.*

## B. Start and Home
- [x] ✅ Splash shows the carved "Screw Club" logo, then fades to Home — *fixed (issue 2). Tapping during the logo skips it: Home came ~1 s sooner* **[b_cold_start_timeline] [b_splash_skip]**
- [x] ✅ Home shows the logo, clubhouse, beaver mascot, coin/wood/star counters and a big green **Play – Level 1** button — *fresh install: 50 coins / 0 / 0, "LEVEL 1"* **[b_home_high_fresh]**
- [x] ✅ Tapping the clubhouse makes it react, and *Build* upgrades it with logs *(Phase 1; the Stage 1 line said "The clubhouse opens soon!")*
  - *The door, window, chimney, tree, giant screw and Maple each react. Upgrade: Garden Fence built, logs 348 → 248, card moved to Window Repair* **[b_build_1] [b_build_2]**. *Round 4 on the Redmi: door creak, chimney puff, Maple waves; Build 340 → 240 logs* **[redmi/b_r6_build_done]**
- [x] ✅ The settings button opens Settings; sound, music and vibration toggles work and are remembered after restarting the app — *all three OFF → app killed → reopened: still OFF (save file and screen agree). Quality LOW/HIGH also kept* **[b_toggles_off] [b_toggles_after_restart]**
- [x] ✅ Android back button on Home asks "Leaving?"; *Stay* closes the window, *Quit* closes the app — *Quit: process ended, launcher in front* **[b_back_leaving] [b_stay]**
- [x] ✅ Home music plays softly and loops without a click — *round 3: the phone logs `music music_home loop True` at start and `music music_game` in levels; Music OFF logs `music stop`, ON starts it again. The loop seam of both music files is smooth (jump at the loop point 51 / 346 vs a normal sample step of ~2,100, so no click in the waveform). Still worth one listen with the volume up (it was 0).*

## C. Tutorial (levels 1–3)
- [x] ✅ A pointing hand shows which screw to tap, then which hole **[c_level1_tutorial] [c_lift]**
- [x] ✅ Tapping anything else makes the hand wiggle; the wrong move is not made
  - *The wrong screw is not lifted and Moves stays 0. Round 3: the wrong tap logs `hand nudge` and the soft `sfx_tap_blocked` sound* **[c_wrong_tap_after]**
- [x] ✅ The hint text at the bottom changes with each step — *L1: "Tap a screw to lift it out" → "Now tap the glowing hole" → "A plank falls when all its screws are out"; L2: "Planks on top cover the holes underneath" → "Put it in a glowing hole" → "Free the top plank to open the way".*
- [x] ✅ Level 1: after the first move the plank swings down on its last screw; after the second it falls **[c_swing_mid] [c_after_move1] [c_fall_1-2]**

## D. Gameplay feel
- [x] ✅ Tapping a screw lifts it with a spin, a small spark and a sound; free holes glow green **in levels 1–3 only** (from level 4 no hint, changed on request in r10, C4-1 **[redmi/l04_glow_r10_lifted]**); from r11 a white ring circles the picked screw on every level (R5-1 **[r5/l04_lift_r11]**) — *lift, gold colour and green glow seen. Round 3 log for one move: `sfx_screw_out` → `sfx_whoosh` → `sfx_screw_in` → `sfx_spark` → `sfx_creak`, with haptics. Sound effects OFF: no sound calls at all.*
- [x] ✅ Tapping the lifted screw again puts it back — *no move counted* **[d_putback]**
- [x] ✅ Tapping a free hole (glowing in levels 1–3) moves the screw there; it turns as it tightens, with sparks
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
- [x] ✅ Switching to another app pauses the level (and the Challenge timer); coming back shows Pause
  - *Home key → back to the game: Pause showing ✅. Also happened by itself when a WhatsApp prompt took over mid-level ✅, and during an incoming phone call (round 3) ✅. Round 4 on the Redmi, level 20: timer 1:00 → 10 s in the background → 0:59 with Pause showing, so the timer did not run while away* **[e_return_from_bg] [redmi/e_r6_before_bg] [redmi/e_r6_after_bg_10s]**
- [x] ✅ Getting stuck on purpose (no way to win) shows "No Moves Left" with *Try Again* and *Home* — *level 12, moves 0→10, 2→11, 3→12, 7→3. Buttons are now *Try Again* and *Undo* (Phase 1). Try Again restarts at 0 moves* **[e_no_moves_left] [e_try_again]**

## F. Challenge levels (10 and 20)
- [x] ✅ "Challenge!" shows under the level name and a timer replaces the moves counter — *new this round; "Time 1:04" fits on one line* **[f_challenge_start]**
- [x] ✅ Timer ticks in the last 10 seconds and turns red — *red at 0:07 (realme) and 0:08 (Redmi) ✅. Round 4: the phone log shows exactly 10 ticks, one per second, the last 3 higher, then the Time's Up sound and a strong vibration; Android shows the sound playing (volume was 0, so not heard by a person)* **[f_timer_red] [redmi/f_r6_timer_red]**
- [x] ✅ Letting time run out shows "Time's Up!" with a free *Retry*
  - *The window shows, Maple stays visible, no coins are taken ✅. Round 4 on the Redmi: Retry restarts at 1:25 with 3 stars, coins unchanged. Note: Android **back** on this window goes **Home** (by design: back = the second button; R2-5).* **[f_times_up] [redmi/f_r6_times_up] [redmi/f_r6_after_retry]**
- [x] ✅ Stars depend on time left (lots of time = 3 stars) — *3 stars with 0:50 / 1:06 left; stars drop to 1 as the timer runs down on screen; limits (45 % / 20 %) checked by unit test.*

## G. Level Complete
- [x] ✅ Confetti falls, the beaver hops, and stars pop in one by one with rising sounds — *seen (sounds not heard)* **[c_fall_3] [c_fall_4]**
- [x] ✅ Coins and wood count up, then fly to totals at the top; new stars fly too **[g_complete_5-8] [g_replay_reward]**
- [x] ✅ *Next* opens the next level; *Replay* and *Home* work — *Next used 19 times in a row (levels 1 → 20). Round 4 found that after a **replay** Next jumped to the furthest level (replay of level 1 → level 20); fixed in r8 (R4-2): Next now always opens the level after the one just won.*
- [x] ✅ Replaying a finished level gives smaller rewards (one quarter) and never lowers best stars — *level 1 replay: +5 / +4 instead of +20 / +16, "Replay reward", stars stay 3. "Never lowers" checked in code (`SaveService.RecordWin` keeps the best) and by unit test.*
- [x] ✅ After level 20, *Next* says "Home" and Home shows "More levels are coming soon!" — *new this round* **[levels/L20_end] [g_after_level20_home]**
- [x] ✅ Progress, coins, wood and stars are kept after closing and reopening the app — *force-stop / reopen, and an upgrade install over the old build: save unchanged.*

## H. Screens and devices
- [x] ✅ Nothing is cut off or hidden by the notch or the home bar on a tall phone (e.g. 20:9)
- [x] ✅ Layout looks right on a tablet (iPad or Android tablet), with the puzzle large and centred — *round 6: a 4:3 Android tablet emulator (1536×2048, 320 dpi) played all 20 levels with real taps, same totals as the phones* **[r6/tablet4x3_home] [r6/tablet4x3_level12]**. *Round 4, simulated on the Redmi with `wm size` (reset afterwards): 1536×2048 (4:3, iPad shape) and 1200×1920 (16:10). Home, level, Pause and Level Complete fit and are centred; level 20 played to the end with taps at the tablet positions. The puzzle is as large as the space between the top bar and the booster bar allows. On 4:3 the upgrade card covered the lower edge of the floating island; fixed in r9 (R4-4). A real tablet was not used* **[redmi/h_tablet_4x3_home] [redmi/h_tablet_4x3_level20] [redmi/h_tablet_4x3_complete] [redmi/h_tablet_16x10_level20]**
- [x] ✅ The puzzle never goes under the top bar or the hint box, including while planks swing — *levels 1, 2, 10, 12 and all of level 12's move frames.*
- [x] ✅ Runs smoothly (about 60 fps) on a mid-range Android phone — *realme: High 59.1–59.4 FPS, Low ~60 FPS (was 28 on High). Older phone (round 4, Redmi Note 9 Pro, Low picked automatically): gameplay 59.8 FPS, paused 29.9 FPS.*
- [x] ⚠️ Vibration works on Android and iPhone, and turns off with the toggle — *Android ✅ on both phones: Android's own vibration history shows a vibration from Screw Club at the exact time of each game haptic (realme 17 / 30 ms, Redmi 12 / 40 ms); with Vibration OFF: **0** vibrations. iPhone ⬜ (no iPhone).*

## I. All 20 levels
- [x] ⚠️ Play every level to the end once — *all **20 / 20** solved on the realme with real taps, each in its best move count, 3 stars each, and the save advanced after every level (485 coins, 344 logs, 60 stars at the end)* **[levels/L03_end … L20_end]**. *All 20 again on the Redmi (round 4), the save advancing after each* **[redmi/levels/L01_end … L19_end] [redmi/h_tablet_4x3_complete]** *(level 20)*
  - *Whether a level **feels** too easy, too hard or confusing needs a human player (the automatic run always plays the perfect solution). What the data shows (round 4): the solver's difficulty rating climbs from 1.0 (level 1) to 5.3 (level 16) in a saw-tooth, with easier "rest" levels after hard ones (4, 10, 13, 17, 19); best solutions grow from 2 to 10 moves; the two Challenge levels (10, 20) are easier puzzles under a timer (65 s / 85 s; the script finished level 20 with 45 s left).*

---

## Test types covered

Short answers for the long list of test types. "N/A" means the type is about something this game does not have (web pages, servers we run, databases, AI models, payments in Phase 1…).

### 1. Functional testing
| Type | Status | How |
|---|---|---|
| Unit | ✅ | 33 EditMode tests: rules, levels, scoring, rewards, time limits, bad input, which level *Next* opens, the stuck check (same answers as before, cheap on every level) |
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
| Exploratory / Ad-hoc | ✅ | Unplanned interruption (WhatsApp prompt), back on Time's Up, quick Retry. Round 4: replaying an old level and pressing *Next* (found R4-2), live screen-size change, Wi-Fi switched on mid-session |

### 2. Non-functional
| Type | Status | Result |
|---|---|---|
| Performance | ✅ | realme: 59–60 FPS on High and Low; worst frame 33 ms; CPU ≈ 1 core of 8. Redmi (older): 59.8 FPS on Low |
| Load / Stress / Spike / Volume / Scalability / Concurrency | N/A | Single-player game, no server of ours under load. The level solver was stress-tested (up to 600,000 states) in unit tests |
| Endurance / Stability | ⚠️ | ~35 minutes of continuous use without errors or slow-down. Round 1 ran 20 minutes. No multi-hour soak |
| Reliability / Recovery | ✅ | Broken save → no crash, fresh start, `.broken` copy kept; killed in background → save intact |
| Security | ⚠️ | See section 4 |
| Usability / Accessibility | ⚠️ | Big buttons, clear hints. **Colour-blind check done (round 4)**, see R4-3: overlapping planks stay easy to tell apart by their 3D edges and shadows (levels 6, 14 and 16 already overlap planks of the *same* colour), but blue/purple look alike with deuteranopia and natural/green with protanopia **[redmi/a_cvd_simulation]**. No screen-reader support (not planned for Stage 1) |
| Compatibility / Portability | ⚠️ | 2 phones: realme (Android 15, MediaTek) and Redmi Note 9 Pro (Android 12, Snapdragon, 2020). Tablet shapes 4:3 and 16:10 simulated. iPhone and a real tablet not tested |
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
| CPU | Home ~1.1 cores, level ~0.9, paused ~0.8 (round 2; fixed by R2-3) |
| **Redmi Note 9 Pro (round 4)** | |
| FPS, gameplay, Low (auto) | 59.8, 1 frame over 25 ms in 10 s, worst 33 ms |
| FPS, paused | 29.9 (R2-3) |
| CPU (Redmi) | level ~0.66 cores, paused ~0.5 cores |
| Memory (PSS, Redmi) | 285–295 MB in levels at the start of the soak (see Endurance) |
| Latency / throughput / capacity (server) | N/A |

### 4. Security
| Type | Status | Finding |
|---|---|---|
| Dependency / configuration | ✅ | Only INTERNET and VIBRATE permissions. All URLs are HTTPS (`blueferal.com`, Google OAuth). No secrets in the code (only public Google client IDs) |
| Data privacy / encryption | ✅ | Round 3: the PlayerPrefs file that holds the sign-in tokens is now excluded from Android cloud backup and device transfer (`Assets/Plugins/Android/ScrewClubBackup.androidlib`); progress is still backed up. Checked in the final merged manifest and the APK. Tokens are still not encrypted on the phone (app-private storage) |
| Authentication / session / JWT / OAuth / rate limiting / penetration / API security | ⬜ | These test the BlueFeral backend, which is a live server we do not run here. Not attacked or load-tested without the owner's permission |
| SQL injection / XSS / CSRF / file upload | N/A | No database, web pages or uploads in the app |

### 5. API testing
⬜ Not in this round. The game talks to `https://www.blueferal.com/api/v1` (12 s timeout, one automatic token refresh). Testing it needs a test account and permission to call the live server.

### 6. Database testing (the save file)
| Type | Status |
|---|---|
| Schema / data validation / migration | ✅ Old saves (version < 2) are upgraded by `SaveService.Load`; an older install was upgraded with its save intact |
| CRUD / transactions | ✅ Written with a temp file + swap, read back after every check |
| Backup / recovery / integrity | ✅ Broken file handled; round 3 adds a last-good copy (`screwclub_save.json.bak`) that is used if the main file is broken or missing. Round 4 on the Redmi: broken main file and missing main file both restored from `.bak`, and `.bak` stays good after the next save (R3-1). The realme's original save was backed up before testing and **restored afterwards** |
| Stored procedures / triggers / indexes / replication | N/A |

### 7. Mobile application testing
| Type | Status |
|---|---|
| Installation / uninstallation / upgrade | ✅ |
| Functional / UI / usability | ✅ (see A–I) |
| Device / OS version / compatibility | ⚠️ two phones (Android 15 and Android 12), two simulated tablet shapes; no iPhone |
| Interruption | ✅ home key, back key, another app taking over (WhatsApp prompt), an incoming phone call, the control centre pulled down mid-session |
| Background process | ✅ pauses and saves; Android may kill it on 3.6 GB phones (known) |
| Memory / CPU / performance | ✅ numbers above |
| Battery | ⚠️ drain not measurable (USB-powered). Round 3 fix: 30 FPS while paused (was 60, ~0.8 CPU cores); temperature normal (35 °C) |
| Network / offline | ✅ round 4: the Redmi had no network at all (Wi-Fi and mobile data off). Start, levels, Challenge, saves, backup restore and Build all worked; the server calls failed quietly with no crash or hang. Wi-Fi switched on mid-session: no change |
| Permission | ✅ no runtime permission prompts needed |
| Screen rotation | ✅ portrait-only in Player Settings. Round 4: screen forced to landscape (both ways) and upside down with auto-rotate off: the game stayed portrait. Phone settings restored |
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
| Visual regression | ✅ round 4: a script compared the same screens from both phones pixel by pixel (both 1080×2400): same layout and content; the only differences are a few pixels of shift from the different camera cut-outs, the coin counts and the confetti. Plus the comparison by eye with round 1 |
| CI/CD, BDD, keyword-driven, cross-browser | N/A / not set up |

### 10. Manual testing techniques
✅ Black box (on the phone), white box (code reading of each fix), grey box (development log), boundary values (star limits ±1, time 45 %/20 %), equivalence classes (first clear / replay, normal / Challenge), state transitions (Home ↔ level ↔ Pause ↔ Level Complete ↔ Time's Up ↔ No Moves Left), error guessing (broken save, broken level file, back key on every window).

### 11. Cloud / DevOps
⚠️ The headless build script `Tools/build_android.sh` was tested and fixed (see below). Docker, Kubernetes, failover, chaos testing: N/A (no servers of ours).

### 12. AI / ML
N/A – the game has no AI model. (The level solver is an exact search, covered by unit tests.)

### 13. Specialized
Recovery ✅, installation ✅, upgrade ✅ (r5 → r6 → r7 → r8 on the Redmi, save kept), configuration (High/Low) ✅, visual ✅ (pixel comparison across phones + by eye), audio files ✅ (round 4: all 17 measured – level, clipping, start delay, loop seams, endings; R4-1 fixed), compatibility ⚠️ (two phones, no iPhone), localization N/A, failover / disaster recovery N/A, safety N/A.

---

## Defects (found in rounds 2–4)

| # | Severity | Problem | Status |
|---|---|---|---|
| R2-1 | Low (tooling) | `Tools/build_android.sh`: a relative output path ended up in `ScrewClub/Builds/…` and the final `ls` failed; the script was not executable | **Fixed** (output path made absolute; `chmod +x`) |
| R2-2 | Low (security) | Sign-in tokens in plain PlayerPrefs + Android backup allowed | **Fixed** – tokens excluded from backups (manifest verified); encryption is optional future work |
| R2-3 | Low (battery) | While paused, the game still renders at 60 FPS (~0.8 CPU cores) | **Fixed and verified on the Redmi** – 29.9 FPS and ~0.5 CPU core while paused, ~60 FPS after Resume (`GameController.SetPaused`) |
| R2-4 | Info | A broken save file starts a fresh game (progress lost, `.broken` copy kept) | **Fixed and verified on the Redmi** – each save keeps the previous one as `.bak`; a broken or missing main file is restored from it (see R3-1). *Reset Saved Progress* deletes the `.bak` too |
| R2-5 | Info | Android back on "Time's Up!" goes Home rather than Retry | **Closed in round 6 – kept as designed** (Back = the second button, like No Moves Left). The window goes away with the timers in Phase 2 |
| R2-6 | Info | Dust puff on the rail is visible but faint | **Fixed and verified on the Redmi** – 22 particles over a wider area (was 12) |
| R3-1 | Low (save) | Found on the Redmi with r5: after a restore from `.bak`, the broken main file stayed in place, so the next save copied it **over** the good `.bak` (the phone's `.bak` held the broken file) | **Fixed in r6** – the broken main file is moved to `.broken` when the backup is used. Verified on the Redmi: broken and missing main file both restored, `.bak` still good afterwards |
| R4-1 | Low (sound) | `sfx_screw_in` and `sfx_time_up` stopped abruptly (the last 5 ms still at about −22 dB), which can click at normal volume. Found by measuring all 17 sound files: no clipping, peaks −1 to −8 dB, every sound starts within 13 ms, both music loops join smoothly | **Fixed in r7** – every sound effect now ends with a 10 ms fade (10 files changed, last sample 0). Same change in the generator `Tools/AudioGen/AudioGen.cs`, so a regenerated set matches |
| R4-2 | Medium (flow) | After **replaying** an old level, *Next* opened the furthest level instead of the next one (replay of level 1 → level 20; after finishing all 20, Next from any replay → level 20 again) | **Fixed in r8** – *Next* opens the level after the one just won (`Progress.NextAfterWin`, unit test). Home's Play button still opens the furthest level. First clears behave as before |
| R4-3 | Info (accessibility) | With colour blindness two plank pairs look alike: blue/purple (deuteranopia, ΔE 2.7) and natural/green (protanopia, ΔE 4.0). Planks still separate by their 3D edges and shadows. The only loss: in level 20 a blue plank lies exactly under the purple one, and its blue rim (a hint that something is underneath) does not show | **Fixed for level 20 in r12 (round 6)** – its top plank is now yellow: yellow on blue scores 61 (deuteranopia) and 57 (protanopia), was 2.7 and 8.4; the blue rim shows again **[r6/tablet4x3_level20_yellow_top_plank]**. The palette stays as it is; new levels from Phase 2 on are checked for look-alike planks lying on top of each other |
| R4-4 | Low (layout) | Tablet 4:3: the upgrade card covered the lower edge of the floating island on Home (clubhouse fully visible). Cause: the space kept free for the island ended at 620 layout units, but the card's log icon reaches 679 | **Fixed in r9 and verified** – `HomeScreen.BottomReserved` 620 → 690; at 4:3 the whole island is now above the card, phone Home unchanged **[redmi/h_tablet_4x3_home_r9] [redmi/b_r9_home_phone]** |
| R4-6 | **Medium (performance)** | Found by the 1-hour soak on the Redmi (r8): in the second pass through the levels, level 12 froze for **1.7 s** right after the first move; both taps of the second move arrived during the freeze and only the first counted (R4-7), so the scripted play went wrong and the level was not finished. Memory had grown (level 12: 342 MB on the first pass, 404 MB on the second; level 1: 285 → 311 MB). Cause: after every move the game checks in the background whether the level can still be won (for "No Moves Left"). That check searched breadth first and kept every position it saw – up to 22,707 full positions per move on level 12, tens of MB of garbage each time – and on a slow phone the garbage collection stopped the game | **Fixed in r9** – the check now searches depth first and keeps only short keys (`Solver.CanStillWin`): at most 530 positions per move on level 12, under 600 on every level. Same answers as the old check on 874 random-play positions (13 of them dead ends) and on the known level 12 dead end (new tests in `StuckCheckTests.cs`). **Verified on the Redmi** (r9 soak, second pass): level 12 won at 59.3 FPS, worst frame 34 ms, 323 MB |
| R4-7 | Info (input) | During a long freeze, two quick taps that arrive in the same frame count as one (seen once, during the R4-6 freeze: a screw was lifted but never placed). Android hands Unity only one tap per finger per frame, so the game cannot recover it | Note – goes away with R4-6; matters only if a phone ever stalls |
| C4-1 | Change (your request) | "After level 3, when a screw is chosen, no hint is needed": the free holes glowed green on every level whenever a screw was lifted | **Done in r10** – `GameController.TapScrew` shows the glow only in tutorial levels (1–3, `"tutorial": true`). The lifted screw still turns gold, and a covered hole still flashes red when tapped (that is feedback on the tap, not a hint). Checked on the Redmi: level 4 no glow, level 2 glow and hand as before **[redmi/l04_glow_r10_lifted] [redmi/l02_glow_r10_lifted]** |
| R4-5 | Info (save) | The backup is the previous save, so a restore can be one change behind (seen: a sound toggle reverted) | By design – note only |
| R5-1 | Medium (feel) | From level 4 (no glowing holes) the gold lifted screw was hard to see on yellow and natural planks | **Fixed in r11 and verified** – white ring around the picked screw (see round 5) |
| R5-2 | Low (flow) | Undo right after a move said "Nothing to undo yet" while pieces were still moving | **Fixed in r11 and verified** – the Undo waits until the pieces stop (see round 5) |

## Still to do
Items 1–4 of the round-3 list (pause FPS, dust, save backup, Challenge background/Retry/ticks, tablet layout, offline) were done in round 4 on the Redmi. The three decisions of round 5 were closed in round 6: Unity stays on 6000.3.29f1, Back on "Time's Up!" stays Home (R2-5), and level 20's top plank is yellow (R4-3).

Needs other hardware or people:
1. iPhone: build the exported Xcode project on a Mac, run it on an iPhone, and feel the haptics.
2. A real tablet (the layout passed on a resized phone screen and on the 4:3 tablet emulator) and a low-end Android phone.
3. One listen with the volume up (the sounds are proven to play and the files were measured, but nobody heard them), and a human play-through for difficulty feel.
4. Redraw `Docs/LevelPreviews/level_020.png` on Windows (R6-4).

## Test closure
Phase 1 is complete on Android: two phones (Android 15 and an older Android 12 phone), offline, and a 4:3 tablet (emulator and resized phone screen). **46 of 49 checklist lines pass**; the other 3 need a Mac/iPhone (2 lines) or a human player. All 9 round-1 issues and all defects from rounds 2–6 are fixed, decided or explained, and verified on a phone or the emulator; rounds 3–4 found and fixed five more (R3-1 backup overwritten, R4-1 sound clicks, R4-2 *Next* after a replay, R4-4 tablet Home layout, R4-6 a 1.7 s freeze and memory growth from the background stuck check), round 5 two (R5-1, R5-2), round 6 two setup fixes (R6-1, R6-2). The iOS version exports a complete Xcode project with 0 errors. No crash or error was logged. The test helpers I used (adb scripts) are not part of the project; the test hooks added to the game are log lines that appear **only in development builds** (`Debug.isDebugBuild`): hole screen positions (`GameController.LogHoleScreenPositions`), and in round 3 sound effects, music, haptics and the tutorial hand nudge. Release builds print none of them.
