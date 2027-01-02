# Screw Club – Phase 2 known issues and honest test status

*1 Jan 2027, after the Phase 2 builds r16 to r20 and the phone tests. What was tested and how: `Docs/Phase2/Phase2_TestChecklist.md`.*

## What was tested
On the realme RMX3782 (Android 15), builds r16 to **r20** (final: `Builds/Android/ScrewClub_dev_r20.apk`):
- **All 30 levels won with 3 stars** (r16), including the hard levels 10, 20 and 30 with their 2.5 × rewards and no timer.
- **Win streak** (hint, +5/+10 bonus, no streak on replays, ended by Restart and Home), **tap to skip**, the **swing guide** in level 2, the **Level Map** (current level at 1, 10, 11, 20, 23 and 30, stars, hard levels, the chapter signs, the test-build jump) and the **save upgrade** from a Phase 1 save.
- **4 issues found and fixed** while testing (P2-1 to P2-4: three overlaps on the Level Map and one streak-saving delay).
- Automatic tests: **46 of 46 pass**; the level checker passes **30 of 30 levels**. No exceptions in the log.
- Not tested: the Redmi, the tablet emulator, a release build, human players (below).

## Known limits (by design, or handled in later phases)
1. **Difficulty is measured by the level checker, not yet by players.** The numbers (1 to 10) come from the best solution's length, the share of dead ends, how many first moves are wrong, and the number of layers. They rise through chapter 1 as planned, but a few human players should play levels 1 to 30 and say where it feels too hard or too easy.
2. **Level 30 is the chapter's hardest level** (difficulty 7.9, 7 planks, best solution 14 moves; level 29 is 6.7). It was won on the phone with 3 stars in 14 moves, but by replaying the checker's solution, not by a person finding it. If players find it too big a jump, it can be swapped for an easier generated layout without code changes.
3. **Colours:** with the colour-blind rule only four clearly different colour groups remain (red, yellow, blue or purple, natural or green), so levels with 5 to 7 planks repeat a colour on planks that do not touch at the start. After a swing two planks of the same colour can end up side by side; they still separate by their 3D edges and shadows.
4. **The win streak survives closing the app** in the middle of a level; only restarting or leaving the level ends it. This is on purpose: a phone call or a low-memory restart should not cost the player the streak.
5. **The Level Map shows chapter 1 (levels 1 to 30)** and a locked sign for chapter 2. It grows to 300 levels with Phase 4; the chapter names after chapter 1 are drafts.
6. **Test builds open locked levels** from the map (so testers can jump anywhere). Release builds keep them locked. The hidden test panel still works as before.
7. **Old saves:** players who played the Phase 1 builds keep their stars and progress, although levels 4–11 and 13–20 now have new, harder layouts; only their saved best move counts are cleared (save version 3).
8. **The win streak has no sound of its own** yet: it uses the combo chime. Add `sfx_streak` to the sound designer's list if you want one.
9. **Server set-up:** `Tools/Backend/seed_screw_club.py` now sends levels 1 to 30 with the hard flag, but it was not run against the BlueFeral server (that needs your OK), so the server still has the Phase 1 level list until someone runs it. *Update 2 Jan 2027: run with your OK and admin token, 117 of 117 calls succeeded (see `Docs/Phase3/Phase3_KnownIssues.md`).*
10. **Level pictures** (`Docs/LevelPreviews/`) are now drawn by a new tool (`LevelChecker frames` + a Python script) in the game's real plank colours, because the old Windows-only preview tool cannot run on this Linux machine.
11. **Still from Phase 1:** Hint, Extra Hole, Hammer and Unscrew, the coin **+**, and the Shop, Skins, Missions and Daily buttons open "Coming soon" (Phase 3). The sounds are placeholders. Online features are in the code but untested on a phone.

## Still needs hardware or people we do not have here
- **Human players** for the difficulty curve (see 1).
- **iPhone, a real tablet and a low-end phone** (as in Phase 1).
- **A listen with the volume up.**
