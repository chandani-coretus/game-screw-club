IMPORTANT, READ FIRST

This game must be developed in Unity with C#, for Android and iOS. Unity is NOT installed on this system, so you cannot open the Unity Editor, press Play or make a build here. Do not ask me to install it, and do not switch to HTML or another engine. Write the complete Unity project files here. My developer will open the project in Unity, test it and create the builds.

Do NOT develop any backend. A separate Backend Developer will handle it. Your scope is the game client only. See section 10.



ROLE

Act as a senior Unity game developer, mobile game designer and UI artist. I am not a developer, so make the technical decisions yourself and explain anything I need to know in plain language.



GAME NAME: Screw Club

STORE TITLE: Screw Club: Wood Puzzle

STUDIO: BlueFeral



1\. CONCEPT

Screw Club is a friendly woodworking club in the forest. Wooden planks are screwed onto a board, and the player moves the screws in the right order so that every plank falls. Each win earns wood to build and decorate the clubhouse, and unlocks club members, badges and tools. It should feel relaxing, tactile and satisfying.

Keep the name, art and wording family friendly, with no double meanings. Use original art, names, levels and UI. Do not copy any existing game.



2\. CORE RULES

\- Tap a screw to unscrew and lift it. Tap an empty hole to screw it in there. Tap the same screw again to put it back.

\- A plank held by two or more screws stays still. With one screw it swings around that screw. With none it falls off the screen.

\- A hole can be used only if it is empty and not blocked. If planks cover it, every one of them must have a hole lined up at that spot.

\- Planks on the same layer collide. Planks on different layers slide over each other.

\- Highlight usable holes while a screw is lifted. A tap on a blocked hole shakes gently and costs nothing.

\- The player wins when every plank has fallen.

\- Normal levels have no timer. If the player gets stuck, offer undo, a booster or a free restart.

\- Challenge levels have a timer. If it ends, offer extra time or a free retry.

\- The same moves must always give the same result on every device.



3\. LEVELS: 300 IN TOTAL

Create 300 unique levels in 10 chapters of 30. Every 10th level is a Challenge level with a timer.

\- Chapter 1, levels 1 to 30: basics, straight planks. Levels 1 to 3 are a guided tutorial with a hand pointer and very little text.

\- Chapter 2, levels 31 to 60: L and T shaped planks.

\- Chapter 3, levels 61 to 90: locked screws that need a key.

\- Chapter 4, levels 91 to 120: triangle and ring planks, more layers.

\- Chapter 5, levels 121 to 150: frozen screws that thaw after three moves.

\- Chapter 6, levels 151 to 180: planks tied together by rope.

\- Chapter 7, levels 181 to 210: rusty screws that need two taps to loosen.

\- Chapter 8, levels 211 to 240: glass planks that shatter when they fall.

\- Chapter 9, levels 241 to 270: holes that open and close after each move.

\- Chapter 10, levels 271 to 300: expert mixes of everything.

Level rules:

\- Raise difficulty gradually and follow each hard level with an easier one.

\- Do not pad the count with copies, mirrored boards or simple colour changes.

\- Handcraft the tutorial and the first level of each new element. For the rest, you may use a level generator, then remove weak or repetitive results.

\- Build an automatic level checker that uses the real game rules. All 300 levels must be proven solvable without boosters. Save each solution and its number of moves.

\- Give me a level report showing level number, chapter, plank count, move count, difficulty and pass or fail.

\- Store every level as a separate data file so levels can be added or changed without changing code.



4\. CLUBHOUSE AND CLUB MEMBERS

\- Every level gives wood. The player spends it on 10 clubhouse areas, one for each chapter, each built in clear stages with a short, satisfying animation.

\- A new club member joins every 25 levels, making 12 original forest characters, each with a name, a woodworking job and a happy reaction to wins.

\- Award badges for goals such as finishing without undo, dropping three planks quickly or playing seven days in a row.

\- Club ranks rise with stars earned: Beginner, Helper, Builder, Expert and Club Master.



5\. LOOK AND INTERFACE

\- It must look like a premium mobile game. Do not use plain boxes, default Unity buttons or emoji as icons.

\- Style: glossy 3D-looking wood with visible grain, shiny metal screws, soft shadows and clear depth between layers, inside a warm forest workshop.

\- Give planks different wood tones so overlapping layers are easy to tell apart.

\- Use chunky wooden buttons that press down when tapped, rounded playful lettering, and coin, star and wood counters that count up.

\- Logo: the words "Screw Club" carved into a wooden sign, with a clear metal screw as part of the design. Show "Wood Puzzle" underneath.

\- Design for portrait phones first and support tablets. Nothing may be cropped, overlapped or hidden by the notch on any screen size.

\- Create the art you can. For any final art, music or sound you cannot produce, add a clean placeholder and list exactly what is needed, with file name and size.



6\. GAME FEEL

\- Screws spin as they rise and turn as they tighten, with small metal sparks.

\- Planks swing with real weight, creak, and fall with a wooden thud, dust and a light screen shake.

\- Dropping several planks quickly shows a combo message and raises the sound pitch.

\- On winning, a club member celebrates with confetti while stars, coins and wood fly to their counters.

\- Add screw, wood, button and win sounds, soft background music, and vibration where the device supports it.



7\. SCREENS

Splash, Home with the clubhouse and a large Play button, Level Map as a winding forest path with 10 chapters, Gameplay, Pause, Level Complete, Stuck or Time Up, Clubhouse, Club Members and Badges, Shop, Daily Reward and Settings. Every screen needs animated transitions and a working way back. The Level Map must scroll smoothly with all 300 levels.



8\. BOOSTERS AND REWARDS

\- Undo: reverses the last move.

\- Extra Hole: adds one empty hole.

\- Hammer: removes one plank.

\- Hint: shows the next useful move from the current position.

\- Extra Time: adds 30 seconds on Challenge levels.

\- Give three of each for free, then sell more for coins.

\- Award 1 to 3 stars per level, based on moves used, or time left on Challenge levels.

\- Coins also unlock screw, screwdriver, plank and board skins that change only the look.



9\. FAIR PLAY

\- Never require a booster, advert or purchase to finish a level.

\- Save the exact puzzle state before any advert and restore it afterwards.

\- Never show an advert in the middle of a level unless the player chooses it for a reward.

\- Use clearly marked placeholder adverts and purchases for now.

\- All 300 levels must be playable offline.



10\. BACKEND IS OUT OF SCOPE

\- Do not create any server, database, API, admin panel, login system or cloud hosting. Do not invent API addresses or keys.

\- Save all progress and settings on the device for now, so the game is fully playable without a backend.

\- Keep all future online features behind simple, separate connection points in the code, using local sample data. These are player account, cloud save, leaderboard, daily reward time check, purchase verification and remote settings.

\- Write a short handover document for the Backend Developer listing each connection point, when the game calls it, what data it sends and what it expects back. She will decide how the backend is built.



11\. UNITY TECHNICAL REQUIREMENTS

\- Use a current Unity LTS version and state the exact version at the start. My developer must open the project with that version.

\- Deliver a complete project with Assets, Packages and ProjectSettings folders, organised clearly, and a .gitignore file.

\- Because the Editor is not available here, include a Unity menu command called "Screw Club > Set Up Project" that creates and connects the scenes, prefabs and UI automatically. Keep manual setup to a minimum.

\- Keep the puzzle rules in plain C#, separate from Unity code, so the rules and all 300 levels can be checked without Unity. Swinging and falling animations must always finish in the position the rules decide.

\- Aim for 60 frames per second on a mid-range Android phone. Pause automatically when the app goes to the background.

\- Avoid paid plugins. List every package used and why.



12\. HOW TO WORK

Stage 1: the project setup, full gameplay, Home, Pause and Level Complete, with the first 20 levels. Then stop, so my developer can make a test build and I can play it and give feedback.

Stage 2: after I approve, add the boosters, Level Map, special elements and levels up to 100.

Stage 3: add levels 101 to 300, the clubhouse, club members, badges, shop, daily reward and settings.



With each stage, provide the project as a zip, simple step by step instructions for opening and running it in Unity, and a checklist of what to test.

Check the code carefully for errors before sending it, and run the rules and level checks here if the tools allow. Be honest about what you tested and what still needs testing inside Unity. Never say the game runs or builds successfully in Unity, because you cannot confirm that here.

