# Screw Club – Phase 1 test checklist

**Setup (developer):** open `ScrewClub` in Unity **6000.3.29f1**, run **Screw Club > Set Up Project**, and read the report window. Any line starting with WARNING or ERROR needs a look. Then open `Scenes/Main` and press Play. For the phone test, make an Android **development build** (it enables the hidden test panel).

Mark each line ✅ / ❌ and add a note or screenshot.

---

## Test run – 31 Dec 2026 (phone, driven over adb)

| | |
|---|---|
| Phone | realme **RMX3782**, Android 15 (API 35), 1080×2400, 3.6 GB RAM, MediaTek MT6835 (8 cores), notch 84×110 px at top centre |
| Build | `ScrewClub/Builds/Android/ScrewClub_dev.apk`, **Development**, IL2CPP ARM64, version 0.1.0, built 30 Dec 17:49 (installed 17:51; no scripts changed since). Built with Unity **6000.3.29f1**. |
| Set Up Project report | `Builds/logs/setup.log`: no WARNING or ERROR lines. |
| Log | No exceptions or errors from the game during the whole run (`adb logcat`). |
| Screenshots | `Docs/Phase1/TestShots_2026-12-31/` (numbers in the notes below, e.g. **[05]**) |
| Not covered | Sound (the phone's media volume was 0, so nothing was audible; the game's audio output was running), tablet, a second (older) phone, how vibration *feels* |

Legend: ✅ pass · ❌ fail · ⚠️ partly / with a note · ⬜ not tested

### Issues found (most important first)

1. **❌ Frame rate on High is about 28 FPS, not 60, on this phone.** The frame-rate log averaged 27.5–28.3 FPS every minute for 20 minutes (Home and gameplay), with normal temperatures (thermal status 0). The game asks for 60 (`GameRoot.cs:52`). On Low it is a steady 60 FPS. The automatic choice `Quality3D.Suggest()` (`Render3D.cs`, RAM ≥ 3500 MB and ≥ 6 cores) picks **High** for this 3.6 GB phone, so new players on phones like this start at about 28 FPS. Suggest raising the limit, or dropping to Low automatically when the frame rate stays low.
2. **❌ The splash animation is almost never seen.** After the Unity logo there is about 3 s of plain brown loading screen. The Screw Club logo then shows for only about 0.3 s, with no screws yet, before Home appears. The 2.2 s timer (`GameRoot.Start`, `Tween.Delay(2.2f, …)`) runs out while the game is still loading, so the drop-in and screw spin-in are skipped. Tap-to-skip can't be tried for the same reason. **[01]**
3. **❌ The sleeping "Z"s are often sideways or upside down and read as "N".** `HomeWorld.Emit` gives every particle a random 0–360° rotation (`HomeWorld.cs:321`), and the snore Zs use it too. Keep the Zs upright (e.g. ±15°). Very clear at night. **[06] [15]**
4. **⚠️ No dust puff is visible when a plank falls.** Falling planks drop off the board and land behind the booster tray. The dust is made at `Camera.BottomY - 0.3` (`GameController.cs:242,251`), which is behind or under the tray, so the player never sees it. **[22] [23]**
5. **⚠️ Shop and Map have no red dot.** Only Skins (!), Missions (3) and Daily (1) do (`Screens.cs:209`, `badges = { null, "!", null, "3", "1" }`). Either the checklist or the build needs changing. **[07]**
6. **⚠️ The screws on the board have no cross slot.** In `Previews/2_Gameplay_Level12.png` every screw shows a "+" slot. On the phone they are plain chrome domes. **[18]**
7. **⚠️ "No Moves Left": Maple is mostly hidden behind the window's ribbon,** so her worried face is hard to see. The white restart icon on the cream window is also hard to see. **[30] [31]**
8. **⚠️ Evening and night look:** the evening sky is grey-teal rather than a warm sunset, and at night the clouds stay bright lavender against the dark sky. **[14]**
9. Note: Android killed the game for low memory **while it was in the background** (lowmemorykiller, 3.6 GB phone). Not a crash, but worth knowing: on such phones, going back to the game after using another app reloads it from the start.

---

## Start
- [ ] ❌ The splash shows the logo dropping in, then the two screws spin in with a click. Tapping skips it.
  - *Seen in 2 runs: Unity logo → ~3 s brown loading screen → Screw Club logo for ~0.3 s (no screws yet) → Home. The animation and tap-to-skip can't be seen. See issue 2. **[01]***
- [ ] ✅ The app icon on the phone is the red plank with the chrome screw.
  - *Checked in the APK (`res/mipmap-*/app_icon.png` and `app_icon_round.png`): red plank with a chrome cross screw on blue. Not checked on the phone's launcher (personal home screen). There is no adaptive (Android 8+) icon, so some launchers may put it inside a white frame. **[02]***

## Home screen (compare with `Previews/1_Home.png` and reference picture 1)
- [ ] ✅ The island, cabin, roof, chimney, trees and Maple are in 3D with soft shadows. Nothing is cut off at the top or bottom on your phone.
  - *Matches the preview closely. The island is a bit smaller than in the preview, but nothing is cut off on 1080×2400. **[03]***
- [ ] ✅ The trees sway, the clouds drift and smoke rises from the chimney.
  - *Clouds drift and smoke rises (seen across frames). The tree sway is in the code (about ±2°) and gentle, easy to miss on a phone. **[06]***
- [ ] ✅ Tapping Maple makes her wave. Tapping the door, tree, chimney, window and giant screw each gives a reaction.
  - *Maple: wakes and waves. Door: swings open and closes. Chimney: puff of smoke. Giant screw: spins and lifts. Tree: shakes. Window: flashes brighter and goes back on the next tap (clearly visible only in the evening or at night). **[04] [05] [15]***
- [ ] ⚠️ After 25 s without touching, Maple falls asleep (Zs float up). A tap wakes her and she waves.
  - *Awake at 20 s, asleep at about 27 s. A tap wakes her and she waves. But the Zs often show as "N", see issue 3. **[06] [04]***
- [ ] ✅ The coin, logs and star counters show the right numbers. The green + opens "Coming soon".
  - *110 coins / 48 logs / 9 stars, the same as the save file. The + opens "Shop – Coin packs, the starter pack and booster bundles arrive in Phase 3." **[08]***
- [ ] ✅ The Settings gear opens Settings, which has only a round red close button.
  - *There is also an "Account" button (from the online update). **[09]***
- [ ] ✅ The LEVEL button pulses gently and opens the right level.
  - *"LEVEL 4" (save: next level 4) opened level 4. **[16]***
- [ ] ⚠️ The Shop, Skins, Map, Missions and Daily buttons show red dots, and each opens "Coming soon" with the phase it arrives in.
  - *All five open "Coming soon" with the right phase (Shop 3, Skins 3, Map 2, Missions 3, Daily 3). **Only Skins, Missions and Daily have red dots**; Shop and Map have none. See issue 5. **[07]***
- [ ] ✅ **Upgrades:** use the test panel (tap the logo 5 times) to add 500 logs. A green Build button appears; tap it and the Garden Fence grows in with an animation, the logs go down, and the card moves on to the next upgrade. Repeat for all 5.
  - *Fence, Window Repair (dust puff on the window), Lanterns, Garden Bench, Mailbox: each animates in, the logs count down (1,000 logs spent in total) and the card moves on, ending at "Clubhouse complete! More in Phase 4". With too few logs the card shows "Next upgrade: … 98/250" and no Build button. **[11] [12] [13]***
- [ ] ⚠️ **Time of day:** the test panel's "Time of day" cycles morning, noon, evening and night. In the evening and at night the windows glow and the sky darkens.
  - *Cycles 8h → 13h → 18.5h → 22h, and back to the real clock. The windows glow in the evening and strongly at night, and the sky darkens. Morning and noon look almost the same. Look notes in issue 8. **[14]***

## Gameplay, level 12 (compare with `Previews/2_Gameplay_Level12.png` and reference picture 2)
- [ ] ⚠️ Open level 12 (test panel: + until "Play 12"). The planks slide in, and the triangle, ring, bar, L and purple bar look like the preview.
  - *The layout matches the preview. The slide-in was too quick to catch in screenshots. The screws have no cross slot, see issue 6. **[17] [18]***
- [ ] ✅ Maple peeks over the top of the frame with arms up. **[17]**
- [ ] ✅ Tapping a screw spins it, lifts it and turns it gold, and the free holes glow. Tapping a glowing hole flies the screw there and twists it in, with a click, a vibration and sparks.
  - *Gold, lifted (with a shadow), free holes glow green. It flies, twists in, and there is a puff and sparks. Android's vibration log shows the game's haptics firing. The click sound couldn't be heard (media volume 0). **[19] [20]***
- [ ] ⚠️ A plank left with one screw swings and settles. A plank with no screws falls with weight and spin, and dust puffs where it lands.
  - *The swing and the fall with spin are good. No dust is visible: planks land behind the booster tray. See issue 4. **[21] [22] [23]***
- [ ] ✅ The Moves number goes up and the stars drop at the right counts.
  - *3 stars at 13 moves, 2 at 14, 2 at 22, 1 at 23 (level limits 13 / 22). **[28] [29]***
- [ ] ✅ **Undo:** after a move, tap Undo. The move is taken back and the count goes from x3 to x2. With nothing to undo, a short message appears.
  - *Moves 1 → 0, screw back in place, x3 → x2. "Nothing to undo yet" message. With 0 Undos left the card shows the 40-coin price. **[24]***
- [ ] ✅ Hint, Extra Hole, Hammer and Unscrew show "works from Phase 3". Hammer shows 80 coins and Unscrew 60. **[25]** *(From build r15 the prices are Hammer 150 and Unscrew 80, as decided on 1 Jan 2027: `Docs/Phase1/Phase1_Decisions.md`.)*
- [ ] ✅ Solve the level in 10 moves (step-by-step solution picture: `Docs/LevelPreviews/level_012.png`) to get 3 stars. Maple cheers and Level Complete shows the stars, coins and logs flying to the totals.
  - *Solved with the 10-move solution: "Great!", Maple jumps and cheers, confetti, 3 stars, "Solved in 10 moves", +20 coins / +16 logs on first clear. The coins and logs fly to temporary total pills at the top (e.g. 130 → 135, 64 → 68 on a replay, "Replay reward" +5/+4). The save file agrees. **[26] [27]***
- [ ] ⚠️ Get stuck on purpose. "No Moves Left" offers Try Again and Undo, and Maple looks worried.
  - *Dead end found with the game's own rules: from the start, moves 0→10, 2→11, 3→12, 7→3. "No Moves Left" appears with Try Again (restarts at 0 moves) and Undo (takes back the last move). Maple's face turns worried, but she is mostly hidden behind the window. See issue 7. **[30] [31] [32]***
- [ ] ✅ Pause shows Resume, Restart, Home and the switches. **[16]**

## Settings
- [ ] ✅ Each switch (Sound effects, Music, Vibration, Quality) changes at once, and stays changed after closing and reopening the app.
  - *All four change at once and are written to the save at once. After closing the app completely and reopening it, they are still OFF / LOW. Switched back to ON / HIGH afterwards. Whether sound and music actually go quiet couldn't be heard (media volume 0). **[09] [10]***
- [ ] ✅ Quality LOW visibly lowers detail and shadows (the island's detail changes fully after restarting the app).
  - *Low: no soft shadows, flatter look, fewer details, and 60 FPS instead of about 28. **[09] [10]***

## Screens and performance
- [ ] ✅ On a phone with a notch, nothing is under the notch or the rounded corners.
  - *Notch 84×110 px at top centre. The counters, gear, pause button and level title all sit below it, and nothing touches the corners. **[03] [16]***
- [ ] ⬜ On a tablet, the layout is centred and not stretched. *No tablet available.*
- [ ] ❌ It feels smooth (60 FPS) on High on a mid-range phone and on Low on an older phone. Please write down the phone models.
  - *realme RMX3782 (Android 15, 3.6 GB, MT6835): **High ≈ 28 FPS** (and High is the automatic choice on this phone), **Low = 60 FPS**. No older phone tested. See issue 1.*
- [ ] ✅ Levels 1–3 still show the tutorial hand, and the other levels do not.
  - *Level 1 shows the hand and "Tap a screw to lift it out". Levels 4, 12 and 13 have no hand. Only levels 1–3 have the tutorial flag in their level files. **[33]***
