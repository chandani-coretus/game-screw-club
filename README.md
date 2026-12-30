# Screw Club: Wood Puzzle – Phase 1 of the 3D upgrade

> **Phase 1 (30 Dec 2026):** logo B with an animated splash, a new app icon, real 3D, the interactive 3D clubhouse Home screen, and the showcase level 12 with the new triangle and ring shapes, in the look of the reference pictures. No ads were added.
> Read `Docs/Phase1/Phase1_ChangeList.md`, test with `Docs/Phase1/Phase1_TestChecklist.md`, and see `Docs/Phase1/Phase1_KnownIssues.md` and `Docs/Phase1/BackendFeatures_AllPhases.md`. Preview pictures are in `Docs/Phase1/Previews/`.
> The developer must run **Screw Club > Set Up Project** again: it switches the project to the 3D renderer.

*(Below: the Stage 1 notes, still valid.)*

BlueFeral · Unity **6000.3.31f1** (Unity 6.3 LTS) · Android and iOS · portrait · app id `com.blueferal.screwclub`

## Start here
1. **Developer:** read `Docs/HowToOpen.md`, open the `ScrewClub` folder in Unity 6000.3.31f1, and run **Screw Club > Set Up Project**.
2. **Testing:** `Docs/Stage1_TestChecklist.md`
3. **What was and was not tested:** `Docs/Stage1_WhatWasTested.md`

## Contents
| Path | |
|---|---|
| `ScrewClub/` | The Unity project (Assets, Packages, ProjectSettings, .gitignore) |
| `Docs/HowToOpen.md` | Step-by-step opening, running and building |
| `Docs/Stage1_TestChecklist.md` | What to test |
| `Docs/Stage1_WhatWasTested.md` | Honest test status |
| `Docs/LevelReport.md` / `.csv`, `Docs/LevelPreviews/` | All 20 levels: moves, difficulty, stars, solution pictures |
| `Docs/ScreenPreviews/` | Preview pictures of Home, tutorial, gameplay and Level Complete, drawn from the real art and level data without Unity (`Tools/ScreenMock`). Mock-ups, not Unity screenshots |
| `Docs/Packages.md` | Every package used and why (no paid plugins) |
| `Docs/ArtAndAudioNeeds.md` | Placeholders and exact files needed |
| `Docs/BackendHandover.md` | Connection points for the Backend Developer (no backend included) |
| `Tools/` | Level checker, level generator, art and sound generators, Unity compile check (Windows; build with `Tools/build_tools.ps1`) |

## Stage 1 scope
Project setup, full gameplay (screws, planks, layers, swinging, falling), tutorial levels 1–3 with a pointing hand, Challenge levels 10 and 20 with a timer and free retry, Splash, Home, Pause (free restart, sound/music/vibration), Level Complete (stars, coins, wood, confetti), No Moves Left, Time's Up, and levels 1–20.

## Level tools (no Unity needed)
```
powershell -ExecutionPolicy Bypass -File Tools/build_tools.ps1
Tools/bin/LevelChecker.exe selftest
Tools/bin/LevelChecker.exe check ScrewClub/Assets/ScrewClub/Resources/Levels Docs --previews
powershell -ExecutionPolicy Bypass -File Tools/UnityStubCheck/run_check.ps1
```
