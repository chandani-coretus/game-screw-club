# Screw Club – Phase 1 known issues and honest test status

*Updated 1 Jan 2027, after the Phase 1 close-out (round 6). The first version of this page was written before Unity or a phone was available; everything below is from real builds, two real phones and an Android tablet emulator.*

## What was tested
- **Built with Unity 6000.3.29f1** (Unity 6.3 LTS) on Linux, headless: Set Up Project, the Android build, the iOS Xcode export and the EditMode tests, with no errors. This is the version the project is made for (`ProjectSettings/ProjectVersion.txt`). Lowest supported systems: Android 7.1 and iOS 15.
- **Two Android phones, six test rounds:** realme RMX3782 (Android 15) and Redmi Note 9 Pro (Android 12, older and slower). All 20 levels won with real taps, each with 3 stars; **46 of the 49 checklist lines pass**, and the other 3 need a Mac and an iPhone (2 lines) or a human player (see below). Details: `Docs/Stage1_TestChecklist.md`.
- **33 automatic tests pass** (rules, all 20 level files, scoring, rewards, time limits, broken input, which level *Next* opens, the stuck check).
- **Speed:** 59–60 FPS in levels on both phones, 30 FPS while paused (saves battery). A 1-hour test on the Redmi: worst frame 34 ms, memory 323 MB.
- **Offline:** the whole game works with no network; online calls fail quietly.
- **Round 6 (close-out, 1 Jan 2027):** the Android adaptive icon (seen on a launcher), the colour-blind fix for level 20 (on the realme and the emulator), the sound files measured again, all 20 levels on a 4:3 Android tablet emulator, and the iOS Xcode export (0 errors). Final build: `Builds/Android/ScrewClub_dev_r15.apk` (r14 with the booster prices decided on 1 Jan 2027, `Docs/Phase1/Phase1_Decisions.md`). See "Round 6" in `Docs/Stage1_TestChecklist.md`.

## Known limits (by design for Phase 1, handled in later phases)
1. **Only level 12 uses the new shapes** (triangle, ring, L). Levels 1–11 and 13–20 are the Stage 1 straight-bar levels in the new 3D look. Phase 2 makes levels 1–20 harder and adds levels 21–30.
2. **Levels 10 and 20 still have the Stage 1 timer.** Following the new brief, Phase 2 turns every 10th level into a hard level with no timer. Android **Back** on the "Time's Up!" window goes Home, like the second button of every other window; this window goes away with the timers in Phase 2.
3. **Placeholders:** Hint, Extra Hole, Hammer and Unscrew, the coin **+**, and the Shop, Skins, Map, Missions and Daily buttons open "Coming soon" (Phase 2–3). The red dots on the Home buttons show sample numbers.
4. **Time of day uses the phone's clock.** Server time comes with daily rewards in Phase 3.
5. **Graphics quality switch:** the board picks up the new detail from the next level, and the home island after restarting the app. Shadows and anti-aliasing change at once.
6. **The sounds are still the Stage 1 placeholders** (list in `Docs/ArtAndAudioNeeds.md`). They are measured clean (no clipping, no clicks, smooth music loops), but a sound designer should make the final ones before launch.
7. **The splash studio name** is plain text ("BlueFeral"). Send a studio logo if you want one.
8. **Colour blindness:** two plank pairs look alike to colour-blind players (blue/purple, natural/green). They still separate by their 3D edges and shadows. The one level where it mattered (level 20, a purple plank exactly on a blue one) now uses a yellow top plank. New levels from Phase 2 on are checked for this.
9. **Online features** (sign-in, cloud save, leaderboards, purchase check) are in the code but not tested on a phone: that needs a test account on the BlueFeral server and your OK to use it.
10. **Low-memory phones** may close the game while it is in the background (seen once on the realme). Going back then restarts it from the splash; progress is saved.

## Still needs hardware or people we do not have here
- **iPhone:** the iOS version compiles and exports a complete Xcode project here, but building and running it needs a Mac with Xcode and an iPhone (also for the vibration feel).
- **A real tablet and a low-end phone:** the 4:3 and 16:10 tablet layouts pass on a resized phone screen, and the 4:3 layout on the Android tablet emulator (all 20 levels); a real tablet and a low-end phone have not been tried.
- **A listen with the volume up:** every sound is proven to play (phone logs, Android's audio output), but the test phones' media volume was 0 and nobody heard them.

## Fixed during Phase 1 (was on the first version of this list)
- Unity was not available → built and tested with Unity 6000.3.29f1.
- Performance not measured → about 60 FPS on both phones (round 1 found 28 FPS on High; fixed).
- Particles might be invisible → sparks, dust and confetti all show on both phones.
- Evening sky grey → warm sunset (round 1 fix).
- The Android adaptive icon was not wired → done: the phone crops the icon to its own shape (circle, squircle, rounded square) without cutting the plank.

## Not in Phase 1 (waiting for your approval)
Phase 2 – feel polish, tutorial pass, levels 1–30. Phase 3 – daily rewards, shop, all boosters, settings extras. Phase 4 – levels 31–300, special screws and performance.
