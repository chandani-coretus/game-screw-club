# Screw Club – Phase 1 change list (30 Dec 2026)

Phase 1 = **logo + one finished Home screen + one finished gameplay level**, in the 3D look of the three reference pictures.
**No ads of any kind were added** (your developer handles ads).

Pictures: `Docs/Phase1/Previews/`. They are drawn from the real game art, level data and 3D models by our own preview tools, not taken from Unity. Unity is the final word on how it looks.

## 1. Logo and app icon
- **Logo B (plank banner)** is now the game logo: "SCREW" in honey wood on a red "CLUB" plank held by two chrome screws (`Resources/Art/logo.png`).
- **Animated splash screen:** the logo drops in with a bounce, then its two screws spin in one after the other with a click sound. Tap to skip. Total about 2 seconds.
- **App icon** (1024 × 1024, no text): a red plank and a big chrome screw on a blue sky. It is set by Set Up Project. The separate Android adaptive layers (foreground and background) are in `Docs/Phase1/AppIcon/`.

## 2. Real 3D, built in code
- Everything in the game world is now real 3D (Unity URP, Universal renderer): wood with grain, chrome Phillips screws, soft sun shadows, reflections on the metal. The models are built by code, so no 3D model files are needed.
- **Graphics quality:** High (shadows, 4× anti-aliasing, more detail) or Low (for weaker phones). The game picks one on first start from the phone's memory and processor, and the player can change it in Settings.

## 3. Home screen (reference picture 1)
- **3D clubhouse island:** log cabin with a red tiled roof (the gable with the CLUB sign faces you), stone chimney with smoke, trees, log pile, stump with a giant screw, mushrooms, flowers, stone path, drifting clouds, and Maple the beaver in a hard hat.
- **Alive:** trees sway, clouds drift, smoke rises, windows and lanterns glow and flicker in the evening. The sky follows the phone's clock (morning, day, evening, night). Maple breathes and blinks, waves, falls asleep after 25 s without a touch (with floating Zs), and celebrates when you come back from a win.
- **Tap reactions:** Maple (waves, or wakes up), door, trees (shake), chimney (puff), windows, stump/giant screw, mailbox (once built); everything else bounces.
- **Clubhouse upgrades with logs:** 5 upgrades (Garden Fence 100, Window Repair 150, Lanterns 200, Garden Bench 250, Mailbox 300 logs). The card shows "Next upgrade" with a progress bar; when you have enough logs a green **Build** button appears, and the new part grows into place with an animation.
- **Top bar:** coin counter with a separate green **+**, logs, stars, and an orange **Settings** gear.
- **Pulsing green "▶ LEVEL N" button.**
- **Bottom menu:** Shop, Skins, Map, Missions, Daily, with red notification dots. These features come in Phases 2–3; for now each opens a "Coming soon" window that says when.

## 4. Gameplay (reference picture 2)
- **3D board:** a wooden tray with a raised frame and gold corner screws on the teal plank wall, with Maple peeking over the top with arms up. Maple cheers when you win and looks worried when you are stuck.
- **New plank shapes:** filled **triangle** and round **ring**, as well as L shapes and straight or angled bars. The rules treat them exactly as they look.
- **Showcase level (level 12)**, laid out like the reference: triangle, ring, crossing bar, L and a hanging bar, with 3 open holes. The level checker confirms it can be solved (10 moves at best, difficulty 4.9 of 10) and that the solution replays the same way every time.
- **Screw feel:** a tapped screw spins up, lifts, tilts and turns gold and glowing; a white ring circles the picked screw so it is easy to see on any plank colour; usable holes glow green in the tutorial levels 1–3 (from level 4 no hint); the screw flies over and twists in with a click, a light vibration, sparks and a little sawdust.
- **Planks:** they slide in at the start, swing on their last screw, and fall with real weight and spin (physics), with dust when they land.
- **Top bar:** orange pause button, big "LEVEL N" title, coin counter with **+**, and a **Moves** panel with 3 stars that drop away as moves go up.
- **Booster tray** with Undo, Hint, Extra Hole, Hammer, Unscrew and their counts. **Undo works now** (take back the last move; every player gets 3 Undo, 2 Hint and 1 Extra Hole as a welcome gift). Boosters you have none of show their coin price (Hammer 80, Unscrew 60). The other boosters say "works from Phase 3".
- **No Moves Left** window now offers **Undo** as well as Try Again.

## 5. Interface style (all screens)
- New glossy candy-style buttons, dark counter pills, cream cards, an orange-framed popup window with a red ribbon title, and a round red close button. All of these are made as stretchable pictures, so they stay sharp on every screen size.
- **Fonts:** Lilita One for titles, numbers and buttons (white with a thick brown outline, as in the references), Fredoka for body text.
- **Settings** rebuilt: only a close button (no "Done"). Sound effects, Music, Vibration and **Graphics Quality** each have an ON/OFF (HIGH/LOW) switch and save immediately. In a level, Settings also shows Resume, Restart and Home.
- **Level Complete** restyled: stars land one by one, then coins and logs count up and fly to the totals, with confetti.
- **Safe area:** everything stays clear of notches and rounded corners. Phones fit by width; tablets fit by height.

## 6. For your developer
- **Set Up Project** (menu Screw Club) now also: switches URP to the Universal 3D renderer (projects from Stage 1 are converted automatically), turns on soft shadows, 4× anti-aliasing and a 60 m shadow distance, creates the 3D materials and the Lilita One text asset, sets the 3D texture import rules, and makes the camera 3D.
- **Hidden test panel** (development builds only): tap the Home logo 5 times. It gives +500 logs and +1000 coins, jumps to any level, changes the time of day and switches the quality.
- **Save file:** version 2. Old saves are upgraded automatically and get the welcome boosters.
- **New tools (Windows, no Unity needed):** `Preview3D` (renders the 3D home and any level), `UIMock` (draws the Home and gameplay previews), and LogoGen `final` (writes the logo, its splash parts and the app icon). All of them build with `Tools/build_tools.ps1`.
- **Physics module** added to the packages (it is part of Unity, so nothing to buy).
