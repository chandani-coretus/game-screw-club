# Screw Club – Phase 2 test checklist and test report

*1 Jan 2027. Phase 2 = feel polish, tutorial and levels 1 to 30 (`Docs/Phase2/Phase2_ChangeList.md`).*

Legend: ✅ pass · ❌ fail · ⚠️ pass with a note / partly tested · ⬜ not tested (reason given)

| | |
|---|---|
| Phone | realme **RMX3782** (Android 15, 1080×2400), driven over USB with `adb`. Before every tap the script checked that Screw Club was the app in front. Twice someone else was using the phone (the notification shade, then another app); no tap was sent until the phone was free again. The Redmi Note 9 Pro and the tablet emulator were not used for Phase 2. |
| Builds | **r16** (first Phase 2 build, full play-through), **r17** (fix P2-1), **r18** (fix P2-2), **r19** (fix P2-3), **r20** (fix P2-4, **final**). Unity 6000.3.29f1, development builds, **0 errors** each. Final test build: `Builds/Android/ScrewClub_dev_r20.apk`. |
| Automated tests | EditMode: **46 passed, 0 failed** (33 in Phase 1), run again on the final code. Level checker rule tests: **18 passed, 0 failed**. |
| Level checker | **30 of 30 levels pass**: solvable, the saved best solution replays, stars come from the best move count, no repeated or mirrored layout, the hard-level rule and the colour-blind rule hold. Report: `Docs/LevelReport.md` / `.csv`. |
| Log | No exceptions or errors from the game (r16 play-through; r18–r20: 16 map openings, level 11 started 5 times and won once). |
| Screenshots | `Docs/Phase2/TestShots_2027-01-01/` (names in **[brackets]**). |
| Phone left as found | The test save was backed up before the r18–r20 tests and put back afterwards (byte-identical, sha256). r20 is installed. The phone was left on its launcher. |

## What was tested

### 1. Hard levels instead of timers
| Check | Result |
|---|---|
| Levels 10, 20 and 30 are hard levels: no clock, gold "Hard Level!" under the title, the note "Hard level: 2.5 x coins and logs!" at the start | ✅ **[09_hard_level10_hud_and_complete] [11_hard_level30_last_level]** |
| Hard level pays 2.5 times: 3 stars = 50 coins and 40 logs (with the streak: +60 coins) | ✅ Level 10: solved in 10 moves, +60 coins, +40 logs (50 + 10 streak bonus). Level 30: 14 moves, +60, +40 **[09] [10_hard_level20_complete] [11]** |
| Window title "Hard Level Complete!" | ✅ |
| No Time's Up window, no ticking, stars from moves only | ✅ No timer on any of the 30 levels (play-through r16) |
| The level after a hard level is easier (11, 21) | ✅ Level checker: 3.6 after 5.3, 4.9 after 6.4; automatic test |
| Level 30 is the last level: the window shows **Home** instead of Next | ✅ **[11]** |

### 2. Levels 1 to 30
| Check | Result |
|---|---|
| All 30 levels won on the phone with 3 stars | ✅ r16: the save ended with 90 stars and a win streak of 24 **[12_home_and_map_after_30_levels_r16]** |
| Difficulty climbs through the chapter | ✅ (checker) 1.0 → 4.4 (levels 1–9), 5.3 (10), 3.6 → 5.9 (11–19), 6.4 (20), 4.9 → 6.7 (21–29), 7.9 (30). ⚠️ Not yet judged by human players (known issue 1) |
| L, triangle and ring planks in more levels | ✅ 18 of 30 levels use at least one. Level 11 from the map **[18_level11_from_map_r19]** |
| Colour-blind rule (no blue+purple or natural+green in one level; planks lying on each other differ) | ✅ Checker and automatic test on all 30 levels |

### 3. Tutorial swing guide (levels 1–3)
| Check | Result |
|---|---|
| Dotted golden arc with an arrow follows the swinging plank, glowing ring on the screw it swings on, then fades | ✅ Level 2 **[04_swing_guide_level2]** |
| Hand, glowing holes and tips still work | ✅ |

### 4. Win sequence extras
| Check | Result |
|---|---|
| Tap to skip shows the final stars, coins, logs and streak at once; buttons still work | ✅ Level 3 **[05_tap_to_skip_level3_streak3]** |
| Streak: first win shows the hint "Win the next level in a row for a streak bonus!" | ✅ Level 1 **[03_level1_complete_streak_hint]** |
| Streak: +5 coins for the 2nd win, +10 from the 3rd | ✅ Level 3: "Win streak 3: +10 coins", +30 coins (20 + 10) **[05]** |
| A replay pays the replay reward and no streak | ✅ Level 5 replay: +5 coins, +4 logs, no streak line **[06_replay_reward_level5]** |
| Restart or leave an unwon level ends the streak | ✅ r20, level 11 with a streak of 3: Pause → **Restart** and Pause → **Home** each set `winStreak` to 0 in the save file at once (log: "win streak ended on level 11") **[19_streak_restart_and_win_r20]**. Undo and replays of won levels do not touch the streak (code review; no automatic test) |
| A win after that adds to the streak | ✅ r20: level 11 won in 6 moves with 3 stars, +30 coins (20 + 10), "Win streak 4: +10 coins", `winStreak` 4 and next level 12 in the save **[19]** |

### 5. Level Map
| Check | Result |
|---|---|
| Map button on Home opens the map, no red dot | ✅ **[01_home_fresh_map_button]** |
| Fresh save: level 1 current, Chapter 1 signpost under it | ✅ **[02_map_fresh_save] [15_map_level1_and_chapter_done_r18]** |
| Won levels show their stars; locked levels grey with a padlock | ✅ **[07_map_after_6_wins]** |
| Current level: bigger green pulsing button with Maple beside it, scrolled into view | ✅ Checked at levels 1, 10, 11, 20, 23 and 30 (r18/r19) **[14] [15] [17]** |
| Hard levels red with a HARD tag | ✅ After fix P2-3 **[17_map_hard_tag_fixed_r19]** |
| Whole chapter won: locked "Chapter 2: Pine Hollow" sign readable above level 30 | ✅ After fix P2-1 **[15]** |
| Test build opens a locked level (toast "Test build: level 9 opened") and returns Home | ✅ **[08_test_build_jump_to_level9_and_back]** |
| Tapping a level on the map starts it | ✅ Level 11 **[18]** |
| Release build keeps locked levels locked | ⬜ Only development builds were tested. The code checks `Debug.isDebugBuild` |

### 6. Save file version 3
| Check | Result |
|---|---|
| Phase 1 save loads in Phase 2: stars and progress kept, best moves of the remade levels cleared, `winStreak` added | ✅ r20: a Phase 1 save (version 2, levels 1–20 won with 3 stars, best moves 2, 4, 4, 3, 4 … 7) pushed to the phone and opened: it became version 3 with `winStreak` 0, all 60 stars and the next level (21) kept, best moves of levels 1–3 and 12 kept (2, 4, 4, 10) and those of levels 4–11 and 13–20 cleared. There is no automatic test for this upgrade (`SaveService.UpgradeToPhase2Levels`) |

## Found and fixed in Phase 2 testing

| # | Severity | Problem | Status |
|---|---|---|---|
| P2-1 | Low (look) | r16, whole chapter won: level 30's stars and Maple covered the text of the locked Chapter 2 sign **[13_map_top_overlap_r16]** | **Fixed in r17** – the sign sits higher (430 units above level 30). Checked on r18 **[15]** |
| P2-2 | Low (look) | r17, level 23 current: Maple stood on top of the button and, at a bend of the path, level 24's button covered her face | **Fixed in r18** – Maple stands beside the current button, on the side away from the path to the next level. Checked at levels 1, 10, 11, 20, 23, 30 **[14] [15] [17]** |
| P2-3 | Low (look) | r18, level 10 current: the HARD tag under the button covered level 9's middle star **[16_map_hard_tag_covers_star_r18]**. On the 7-level wave of the path this happens wherever the level below sits almost straight under a hard level (levels 10, 70, 80 … in Phase 4) | **Fixed in r19** – the tag sits on the button's bottom rim, and where the path runs straight down it moves 40 units to the side, still on the button. Checked at levels 10 (current and won), 20 and 30 **[17]** |
| P2-4 | Low | r19: after Restart or Home on an unwon level the streak was ended in memory but written to the save only later (on the next win or when the app went to the background). Force-closing the app in between brought the streak back | **Fixed in r20** – ending the streak writes the save at once. Checked on the phone (see section 4) |

## Not tested (needs hardware or people we do not have here)
- **Human players** for the difficulty curve.
- **Redmi, tablet emulator, iPhone, a real tablet and a low-end phone** for the Phase 2 screens. The Level Map uses the same canvas scaling as the Phase 1 screens, which passed on the 4:3 tablet emulator.
- **A release build** (locked levels on the map).
- **The server set-up script** was changed but not run against the BlueFeral server (that needs your OK).
