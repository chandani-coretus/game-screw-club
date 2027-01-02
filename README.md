# Screw Club: Wood Puzzle – Phase 2: feel polish, tutorial and levels 1 to 30

> **Phase 2 (1 Jan 2027):** levels 21 to 30 added and levels 4–11 and 13–20 remade harder; every 10th level is a **hard level** (no timer, 2.5 × coins and logs) and the timers are gone; **win-streak bonus** and **tap to skip** on the win screen; a **swing guide** in tutorial levels 1–3; the **Level Map** with chapters; every level checked for colour-blind look-alike colours. No ads were added.
> Read `Docs/Phase2/Phase2_ChangeList.md`, the test results in `Docs/Phase2/Phase2_TestChecklist.md` and `Docs/Phase2/Phase2_KnownIssues.md`. Test build: `Builds/Android/ScrewClub_dev_r20.apk` (46 of 46 automatic tests pass, all 30 levels pass the level checker).


> **Phase 1 (30 Dec 2026):** logo B with an animated splash, a new app icon, real 3D, the interactive 3D clubhouse Home screen, and the showcase level 12 with the new triangle and ring shapes, in the look of the reference pictures. No ads were added.
> Read `Docs/Phase1/Phase1_ChangeList.md`, test with `Docs/Phase1/Phase1_TestChecklist.md`, and see `Docs/Phase1/Phase1_KnownIssues.md` and `Docs/Phase1/BackendFeatures_AllPhases.md`. Preview pictures are in `Docs/Phase1/Previews/`.
> The developer must run **Screw Club > Set Up Project** again: it switches the project to the 3D renderer.
> **Phase 1 close-out (1 Jan 2027, round 6):** Android adaptive icon, a colour-blind fix for level 20, all 20 levels on a 4:3 tablet emulator, and a headless iOS Xcode export (`Tools/export_ios.sh`). Final test build: `Builds/Android/ScrewClub_dev_r15.apk` (r14 with the booster prices decided in `Docs/Phase1/Phase1_Decisions.md`). Status: `Docs/Stage1_TestChecklist.md` (round 6) and `Docs/Phase1/Phase1_KnownIssues.md`.

*(Below: the Stage 1 notes, still valid.)*

BlueFeral · Unity **6000.3.29f1** (Unity 6.3 LTS) · Android and iOS · portrait · app id `com.blueferal.screwclub`

## Start here
1. **Developer:** read `Docs/HowToOpen.md`, open the `ScrewClub` folder in Unity 6000.3.29f1, and run **Screw Club > Set Up Project**.
2. **Testing:** `Docs/Stage1_TestChecklist.md`
3. **What was and was not tested:** `Docs/Stage1_WhatWasTested.md`

## Contents
| Path | |
|---|---|
| `ScrewClub/` | The Unity project (Assets, Packages, ProjectSettings, .gitignore) |
| `Docs/HowToOpen.md` | Step-by-step opening, running and building |
| `Docs/Stage1_TestChecklist.md` | What to test |
| `Docs/Stage1_WhatWasTested.md` | Honest test status |
| `Docs/LevelReport.md` / `.csv`, `Docs/LevelPreviews/` | All 30 levels: shapes, moves, difficulty, stars, solution pictures |
| `Docs/ScreenPreviews/` | Preview pictures of Home, tutorial, gameplay and Level Complete, drawn from the real art and level data without Unity (`Tools/ScreenMock`). Mock-ups, not Unity screenshots |
| `Docs/Packages.md` | Every package used and why (no paid plugins) |
| `Docs/ArtAndAudioNeeds.md` | Placeholders and exact files needed |
| `Docs/BackendHandover.md` | Connection points for the Backend Developer (no backend included) |
| `Tools/` | Level checker, level generator, art and sound generators, Unity compile check (Windows; build with `Tools/build_tools.ps1`) |

## Stage 1 scope
*(Phase 2 replaced the Challenge timers with hard levels and removed Time's Up.)* Project setup, full gameplay (screws, planks, layers, swinging, falling), tutorial levels 1–3 with a pointing hand, Challenge levels 10 and 20 with a timer and free retry, Splash, Home, Pause (free restart, sound/music/vibration), Level Complete (stars, coins, wood, confetti), No Moves Left, Time's Up, and levels 1–20.

## Level tools (no Unity needed)
```
powershell -ExecutionPolicy Bypass -File Tools/build_tools.ps1
Tools/bin/LevelChecker.exe selftest
Tools/bin/LevelChecker.exe check ScrewClub/Assets/ScrewClub/Resources/Levels Docs --previews
powershell -ExecutionPolicy Bypass -File Tools/UnityStubCheck/run_check.ps1
```
On Linux (or a Mac) the same tools run with the Mono that ships inside Unity:
```
M=<Unity folder>/Editor/Data/MonoBleedingEdge
$M/bin/mono $M/lib/mono/4.5/csc.exe -nologo -optimize+ -out:Tools/bin/LevelChecker.exe -r:System.Drawing.dll Tools/LevelChecker/*.cs ScrewClub/Assets/ScrewClub/Scripts/Core/*.cs
$M/bin/mono Tools/bin/LevelChecker.exe check ScrewClub/Assets/ScrewClub/Resources/Levels Docs
$M/bin/mono Tools/bin/LevelChecker.exe generate ScrewClub/Assets/ScrewClub/Resources/Levels 4 30 --keep 12 --threads 6   # writes new layouts!
$M/bin/mono Tools/bin/LevelChecker.exe recolour ScrewClub/Assets/ScrewClub/Resources/Levels
$M/bin/mono Tools/bin/LevelChecker.exe frames ScrewClub/Assets/ScrewClub/Resources/Levels /tmp/frames
python3 Tools/LevelChecker/frames_preview.py /tmp/frames Docs/LevelPreviews
```
