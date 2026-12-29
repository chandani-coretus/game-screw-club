# Screw Club – Stage 1: what was tested here, and what still needs testing in Unity

Unity is **not installed** on the computer where this was made (as agreed). So **nobody has run the game or made a build yet.** Your developer's first test build is the real first test.

## Tested here
| Check | How | Result |
|---|---|---|
| Puzzle rules | 18 automatic rule tests (`Tools/bin/LevelChecker.exe selftest`): staying still, swinging, falling, covered and blocked holes, layers, screws stopping swings, chain reactions, illegal moves, determinism, file round trip, solver, maths, stars and rewards | **18 passed, 0 failed** |
| All 20 levels | Level checker: file and layout validation, solved by exhaustive search without boosters, replayed twice to prove identical results, saved solution verified, duplicates and mirror images, Challenge every 10th level | **20 passed, 0 failed** (see `Docs/LevelReport.md` and the pictures in `Docs/LevelPreviews/`) |
| Level pictures | Start position and every solution move drawn as pictures, several checked by eye (swings, stops, stacked screws) | Correct |
| Unity scripts compile (partial) | All 25 game scripts (including the 8 rules files), 3 editor scripts and the test script compiled with the C# compiler on this PC against hand-made **stand-ins** for Unity (`Tools/UnityStubCheck/run_check.ps1`), in two passes (Android + new input; iOS + editor + tests + old input) | **No errors, no warnings** |
| Independent code review | A separate reviewer read every Unity script for Unity 6 naming errors and runtime bugs. It found no naming errors and 11 behaviour issues (windows reopening while closing, a win counted after a quick restart, effects drawn behind the win window, a fade that could stay dark after an error, button overlap, save-file safety and others). **All 11 were fixed** and the compile check run again | Done |
| Art and sounds | All 70 pictures and 17 sounds generated and checked by eye on contact sheets | Done |

### What the compile check proves and does not prove
It proves the scripts have no C# mistakes **against the stand-ins**, which I wrote to match Unity 6 as closely as I know it.
It does **not** prove that every Unity feature used exists with exactly that name in 6000.3.31f1, or that anything looks or behaves right. If Unity shows a compile error, it will most likely be a small name difference. Please send it to me.

## Still needs testing in Unity (cannot be done here)
- Opening the project in 6000.3.31f1, package download, and **Set Up Project** (TextMeshPro import, font asset, URP 2D asset, scene, prefab, player settings)
- How everything **looks**: sizes of planks, screws and holes, layering and shadows, button and window layout, text fit, notch and tablet layouts
- How everything **feels**: animation timing, swing weight, sounds, vibration, combo messages, confetti, flying coins
- That swing and fall animations always finish exactly where the rules say (the code snaps to the rule position at the end, but it must be seen)
- Touch input on real phones, Android back button, pausing when the app goes to the background
- Save file on device (progress kept after restart)
- Frame rate on a mid-range Android phone (target 60 fps)
- Android (IL2CPP, ARM64) and iOS builds
- The full checklist: `Docs/Stage1_TestChecklist.md`

## Known limits of Stage 1 (by plan)
- Undo, Extra Time and the other boosters, the Level Map and special elements come in **Stage 2**
- The clubhouse, members, badges, shop and daily reward come in **Stage 3** (tapping the clubhouse says it opens soon)
- Mascot, clubhouse, app icon and all sounds are placeholders (`Docs/ArtAndAudioNeeds.md`)
- Online features are local stand-ins only (`Docs/BackendHandover.md`)
