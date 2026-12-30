# Screw Club – Phase 1 test checklist

**Setup (developer):** open `ScrewClub` in Unity **6000.3.31f1**, run **Screw Club > Set Up Project**, and read the report window. Any line starting with WARNING or ERROR needs a look. Then open `Scenes/Main` and press Play. For the phone test, make an Android **development build** (it enables the hidden test panel).

Mark each line ✅ / ❌ and add a note or screenshot.

## Start
- [ ] The splash shows the logo dropping in, then the two screws spin in with a click. Tapping skips it.
- [ ] The app icon on the phone is the red plank with the chrome screw.

## Home screen (compare with `Previews/1_Home.png` and reference picture 1)
- [ ] The island, cabin, roof, chimney, trees and Maple are in 3D with soft shadows. Nothing is cut off at the top or bottom on your phone.
- [ ] The trees sway, the clouds drift and smoke rises from the chimney.
- [ ] Tapping Maple makes her wave. Tapping the door, tree, chimney, window and giant screw each gives a reaction.
- [ ] After 25 s without touching, Maple falls asleep (Zs float up). A tap wakes her and she waves.
- [ ] The coin, logs and star counters show the right numbers. The green + opens "Coming soon".
- [ ] The Settings gear opens Settings, which has only a round red close button.
- [ ] The LEVEL button pulses gently and opens the right level.
- [ ] The Shop, Skins, Map, Missions and Daily buttons show red dots, and each opens "Coming soon" with the phase it arrives in.
- [ ] **Upgrades:** use the test panel (tap the logo 5 times) to add 500 logs. A green Build button appears; tap it and the Garden Fence grows in with an animation, the logs go down, and the card moves on to the next upgrade. Repeat for all 5.
- [ ] **Time of day:** the test panel's "Time of day" cycles morning, noon, evening and night. In the evening and at night the windows glow and the sky darkens.

## Gameplay, level 12 (compare with `Previews/2_Gameplay_Level12.png` and reference picture 2)
- [ ] Open level 12 (test panel: + until "Play 12"). The planks slide in, and the triangle, ring, bar, L and purple bar look like the preview.
- [ ] Maple peeks over the top of the frame with arms up.
- [ ] Tapping a screw spins it, lifts it and turns it gold, and the free holes glow. Tapping a glowing hole flies the screw there and twists it in, with a click, a vibration and sparks.
- [ ] A plank left with one screw swings and settles. A plank with no screws falls with weight and spin, and dust puffs where it lands.
- [ ] The Moves number goes up and the stars drop at the right counts.
- [ ] **Undo:** after a move, tap Undo. The move is taken back and the count goes from x3 to x2. With nothing to undo, a short message appears.
- [ ] Hint, Extra Hole, Hammer and Unscrew show "works from Phase 3". Hammer shows 80 coins and Unscrew 60.
- [ ] Solve the level in 10 moves (step-by-step solution picture: `Docs/LevelPreviews/level_012.png`) to get 3 stars. Maple cheers and Level Complete shows the stars, coins and logs flying to the totals.
- [ ] Get stuck on purpose. "No Moves Left" offers Try Again and Undo, and Maple looks worried.
- [ ] Pause shows Resume, Restart, Home and the switches.

## Settings
- [ ] Each switch (Sound effects, Music, Vibration, Quality) changes at once, and stays changed after closing and reopening the app.
- [ ] Quality LOW visibly lowers detail and shadows (the island's detail changes fully after restarting the app).

## Screens and performance
- [ ] On a phone with a notch, nothing is under the notch or the rounded corners.
- [ ] On a tablet, the layout is centred and not stretched.
- [ ] It feels smooth (60 FPS) on High on a mid-range phone and on Low on an older phone. Please write down the phone models.
- [ ] Levels 1–3 still show the tutorial hand, and the other levels do not.
