# Screw Club – Phase 2 change list (1 Jan 2027)

Phase 2 = **feel polish, tutorial and levels 1 to 30**, following the plan (`Screw Club all phases report and production plan.docx`) and the new brief confirmed on 1 Jan 2027 (`Docs/Phase1/Phase1_Decisions.md`).
**No ads of any kind were added** (your developer handles ads). Test results: `Docs/Phase2/Phase2_TestChecklist.md`.

## 1. Hard levels instead of timers
- **Every 10th level is a hard level** (10, 20, 30): a harder puzzle with **no timer** that pays **2.5 times the coins and logs** (50 coins and 40 logs for 3 stars in chapter 1, instead of 20 and 16).
- The HUD shows a gold **"Hard Level!"** under the level title, and a short note "Hard level: 2.5 x coins and logs!" when the level starts. The Level Complete window says **"Hard Level Complete!"**. On the Level Map a hard level is a red button with a **HARD** tag.
- **The level after a hard level is easier** (11, 21), so the player gets a breather.
- **All timers are gone:** the clock, the ticking, the "Time's Up!" window and time-based stars. Stars always come from the move count. Old saves and old level files still load: a level file marked "challenge" reads as a hard level and its time limit is ignored.

## 2. Levels 1 to 30
- **Levels 21 to 30 are new**, and **levels 4 to 11 and 13 to 20 were remade harder** ("harder from level 3"). Levels 1 to 3 (tutorial) and level 12 (the showcase) are kept.
- Difficulty now climbs through the chapter (1 = very easy, 10 = very hard): levels 4–9 go from 2.7 to 4.4, levels 11–19 from 3.6 to 5.9, levels 21–29 from 4.9 to 6.7. The hard levels are **5.3 (level 10), 6.4 (level 20) and 7.9 (level 30)**, each harder than the level before it, and levels 11 and 21 drop back (3.6 and 4.9). Best solutions grew from 3–10 moves (levels 4–20 in Phase 1) to 5–12 moves, and 14 for level 30. Before, levels 4–20 rated 1.8 to 5.3 and the two timed levels only 2.9 and 3.9.
- **More shapes:** L planks from level 10, filled triangles from level 17, round rings from level 22 (and in level 12), alongside straight and angled bars. 18 of the 30 levels use at least one of them; levels 24 and 12 use all three. Up to 4 layers of planks from level 25.
- Every level was made by our level generator, then proven by the level checker: it can be solved, the saved best solution replays exactly, the star limits come from the best move count, and no layout repeats another (also not mirrored). Report: `Docs/LevelReport.md` / `.csv`.
- **Colour-blind check on every level:** blue/purple and natural/green look alike to many colour-blind players. Because planks swing and end up touching planks they started away from, **no level uses both colours of such a pair**, and planks that lie on each other never share a colour. The generator picks colours by this rule, `LevelChecker recolour` fixes a level with the fewest colour changes (colours are look only, so solutions stay the same), and the checker and an automatic test fail any level that breaks it. In level 12 the L plank is now yellow and the hanging bar natural wood (they were green and purple).

## 3. Tutorial levels 1 to 3: swing guide
- The **hand**, **glowing holes** and **one tip per level** were already there. New: the **swing guide**. When a plank swings on its last screw in a tutorial level, a dotted golden arc with an arrow follows the path of the plank's far end, and a glowing ring marks the screw it swings on. The dots appear in step with the swing, then fade.
- The tip in level 1 now explains it: "One screw left: the plank swings. Take it out to drop it!"

## 4. Win sequence extras
- **Tap to skip:** tapping the Level Complete window (or the dark area around it) while the stars and rewards are still counting shows the final stars, coins, logs and streak at once. The buttons work as before.
- **Win streak bonus:** winning new levels in a row pays **+5 coins for the 2nd win and +10 coins from the 3rd on**. The window shows "Win streak 3: +10 coins" (after the first win: "Win the next level in a row for a streak bonus!").
- Rules that keep it fair: only the **first win of a level** counts (replays neither add to the streak nor pay it, so it cannot be farmed); **restarting** a level you have not won yet (also from the No Moves Left window) or **leaving** it (Home, or jumping to another level) ends the streak. Undo does not end it. The streak is saved (`winStreak` in the save file), and ending it writes the save at once (r20), so closing the app cannot bring it back.

## 5. Level Map with chapters
- The Home **Map** button now opens the **Level Map**: a winding path of level buttons over the forest, level 1 at the bottom, with screw-hole dots between the levels.
- **Chapter signposts:** a wooden sign "Chapter 1: The Workshop – Levels 1 to 30" under the first level, and a locked "Chapter 2: Pine Hollow – coming soon" sign above level 30 (levels 31 to 300 come in Phase 4).
- **Current level:** a bigger, gently pulsing green button with Maple standing beside it, on the side away from the path, so she never covers a button, star or sign. The map opens scrolled to it.
- **Stars:** each won level shows its 1 to 3 stars. **Hard levels** are red with a HARD tag. **Locked levels** are grey with a padlock; tapping one says which level to win first.
- Any won level can be replayed from the map. **Testers can jump to any level:** in development builds a locked level opens too (with a "Test build" note). Release builds keep them locked.
- Back (the Home button or Android Back) returns Home. The Map button's red dot was removed.
- Fixed during testing (r17 to r19): the locked Chapter 2 sign sits higher, so level 30's stars no longer cover its text; Maple stands beside the current level instead of on top of it; the HARD tag sits on the button's bottom rim so it no longer covers the stars of the level below.

## 6. Tools and server
- **Level checker:** checks the hard-level rule and the colour-blind rule, lists the plank shapes of each level, and no longer writes time limits. `LevelChecker generate` can keep hand-made levels (`--keep 1,2,3,12`), makes L, triangle and ring planks, and picks colour-safe tones.
- **Server set-up script** (`Tools/Backend/seed_screw_club.py`): sends levels 1 to 30 with a `hard` flag and the 2.5 reward multiplier instead of the timer; the highest reward of one level is raised to 70 coins (50 for a hard level plus up to 10 streak bonus). Analytics send `hard` instead of `challenge` with each level win. *The script was changed but not run against the server (that needs your OK).*
- **Save file version 3:** adds `winStreak`, and clears the saved best move counts of levels 4–11 and 13–20 (their layouts changed). Stars and progress are kept. Cloud copies from older versions get the same treatment.
- **Level pictures** (`Docs/LevelPreviews/`): all 30 levels, start position and every move of the best solution, now in the game's plank colours. Drawn from `LevelChecker frames` by a small Python script, because the old preview tool needs Windows.
- **Automatic tests** updated: hard level every 10th level, hard levels pay 2.5 times, streak bonus values, 30 numbered levels in chapter 1 with names, the colour-blind rule on every level, and that each hard level is harder than the level before it and the level after it is easier.
