# Screw Club – Phase 1 known issues and honest test status

## What was tested here
- **All Unity scripts compile** against stand-ins of the Unity API, in two passes: Android with the new Input System, and iOS with the editor scripts and tests. **Unity itself is not installed on this machine, so the game has not been run in Unity yet.** The first time your developer opens it, small fixes may be needed. Please send the Console messages.
- **All 20 levels pass the level checker** (solvable, deterministic replay, at rest at the start), and the **18 rule tests pass**.
- **The 3D models were checked visually** with our own renderer (`Tools/Preview3D`), using the same model code the game uses. That is how the preview pictures were made.

## Known issues and limits
1. **Colours and lighting are close but not exact.** Our preview renderer is not Unity's. The brightness of the sun, shadows and sky may need a small tweak once seen on a phone (one place in code: `Lighting3D`).
2. **Quality switch:** the board picks up the new detail from the next level. The home island fully changes detail after restarting the app. Shadows and anti-aliasing change immediately.
3. **Only level 12 uses the new shapes** (triangle, ring, L). Levels 1–11 and 13–20 are still the Stage 1 straight-bar levels in the new 3D look. Phase 2 brings 30 tuned levels with the new shapes.
4. **Placeholders:** Hint, Extra Hole, Hammer and Unscrew, the coin +, and the Shop, Skins, Map, Missions and Daily buttons open "Coming soon" (Phase 2–3). The red dots show sample numbers.
5. **Time of day uses the phone's clock.** Server time comes with daily rewards in Phase 3.
6. **Sparkle and dust particles** use the sprite shader. It should draw in the 3D renderer; if particles are invisible on the phone, that is a one-line material change.
7. **The splash studio name** is plain text ("BlueFeral"). Send a studio logo if you want one.
8. **The sounds are still the Stage 1 placeholders** (see `Docs/ArtAndAudioNeeds.md`).
9. **The Android adaptive icon layers** are in `Docs/Phase1/AppIcon/` but are not wired into Player Settings. The single 1024 icon is used on all devices.
10. **Performance has not been measured on a phone.** The home scene is about 100k triangles on High and much less on Low. Please report the FPS and phone models.
11. **Levels 10 and 20 still have the Stage 1 timer.** Following the new brief, Phase 2 turns every 10th level into a hard level with no timer, and "Remove Screw" replaces "Extra Time".

## Not in Phase 1 (waiting for your approval)
Phase 2 – feel polish, tutorial pass, 30 levels. Phase 3 – daily rewards, shop, all boosters, settings extras. Phase 4 – remaining levels and performance.
