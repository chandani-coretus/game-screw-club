# Screw Club – Stage 1 test checklist

Tick each line on a real Android phone, and on an iPhone if possible. Note the device and anything odd.
Use *Screw Club > Reset Saved Progress* in the Editor (or reinstall the app) to start fresh.

## A. Opening and setup (developer)
- [ ] Project opens in Unity **6000.3.31f1** with no red errors in the Console
- [ ] *Screw Club > Set Up Project* finishes, and its window lists no ERROR lines
- [ ] *Edit > Project Settings > Graphics* shows **ScrewClubURP** as the render pipeline (if the setup window says it could not create it, make one via *Assets > Create > Rendering > URP Asset (with 2D Renderer)* and assign it there and under *Quality*)
- [ ] Titles look clean, with a soft shadow under each letter and no stray marks next to the letters
- [ ] *Screw Club > Run Rule Tests* shows 18 passed, 0 failed
- [ ] *Screw Club > Check Levels* shows 20 levels, 0 with problems
- [ ] Test Runner (EditMode) is all green
- [ ] Android build installs and starts; iOS build runs from Xcode

## B. Start and Home
- [ ] Splash shows the carved "Screw Club" logo, then fades to Home
- [ ] Home shows the logo, clubhouse, beaver mascot, coin/wood/star counters and a big green **Play – Level 1** button
- [ ] Tapping the clubhouse shows "The clubhouse opens soon!"
- [ ] The settings button opens Settings; sound, music and vibration toggles work and are remembered after restarting the app
- [ ] Android back button on Home asks "Leaving?"; *Stay* closes the window, *Quit* closes the app
- [ ] Home music plays softly and loops without a click

## C. Tutorial (levels 1–3)
- [ ] A pointing hand shows which screw to tap, then which hole
- [ ] Tapping anything else makes the hand wiggle; the wrong move is not made
- [ ] The hint text at the bottom changes with each step
- [ ] Level 1: after the first move the plank swings down on its last screw; after the second it falls

## D. Gameplay feel
- [ ] Tapping a screw lifts it with a spin, a small spark and a sound; free holes glow green
- [ ] Tapping the lifted screw again puts it back
- [ ] Tapping a glowing hole moves the screw there; it turns as it tightens, with sparks
- [ ] Tapping a covered hole shakes it with a red flash, wiggles the plank on top and buzzes softly
- [ ] A plank with one screw left swings with weight, creaks, overshoots a little and settles
- [ ] A swinging plank stops against planks on the same layer and against any screw
- [ ] Planks on different layers pass over each other
- [ ] A plank with no screws falls off the bottom with a thud, a dust puff and a light screen shake
- [ ] Dropping planks on consecutive moves shows "Nice!", "Great!" … with rising pitch
- [ ] **After every animation, pieces sit exactly where they should, with no drift or overlap**
- [ ] Moves counter and the three small stars update correctly

## E. Pause, background, stuck
- [ ] Pause button: the game freezes; *Resume*, *Restart* (free) and *Home* work; toggles work here too
- [ ] Android back button during a level opens Pause; pressing it again resumes
- [ ] Switching to another app pauses the level (and the Challenge timer); coming back shows Pause
- [ ] Getting stuck on purpose (no way to win) shows "No Moves Left" with *Try Again* and *Home*

## F. Challenge levels (10 and 20)
- [ ] "Challenge!" shows under the level name and a timer replaces the moves counter
- [ ] Timer ticks in the last 10 seconds and turns red
- [ ] Letting time run out shows "Time's Up!" with a free *Retry*
- [ ] Stars depend on time left (lots of time = 3 stars)

## G. Level Complete
- [ ] Confetti falls, the beaver hops, and stars pop in one by one with rising sounds
- [ ] Coins and wood count up, then fly to totals at the top; new stars fly too
- [ ] *Next* opens the next level; *Replay* and *Home* work
- [ ] Replaying a finished level gives smaller rewards (one quarter) and never lowers best stars
- [ ] After level 20, *Next* says "Home" and Home shows "More levels are coming soon!"
- [ ] Progress, coins, wood and stars are kept after closing and reopening the app

## H. Screens and devices
- [ ] Nothing is cut off or hidden by the notch or the home bar on a tall phone (e.g. 20:9)
- [ ] Layout looks right on a tablet (iPad or Android tablet), with the puzzle large and centred
- [ ] The puzzle never goes under the top bar or the hint box, including while planks swing
- [ ] Runs smoothly (about 60 fps) on a mid-range Android phone
- [ ] Vibration works on Android and iPhone, and turns off with the toggle

## I. All 20 levels
- [ ] Play every level to the end once. Note any level that feels too easy, too hard or confusing
  (the level report in `Docs/LevelReport.md` shows the intended moves and difficulty)
