# Screw Club – How to open and run Stage 1 in Unity

**Unity version: 6000.3.29f1 (Unity 6.3 LTS).** Please use exactly this version: every Phase 1 build and phone test was made with it (`ProjectSettings/ProjectVersion.txt`). A later 6000.3 patch also opens the project (Unity upgrades it on open), but then test again before a release.
The project was written on a computer without Unity, so these steps are the first time it is opened in the Editor.

## 1. Open the project
1. Unzip `ScrewClub_Stage1.zip` to a short path, e.g. `C:\Projects\ScrewClub_Stage1\`.
2. In **Unity Hub**: *Add > Add project from disk* and pick the inner **`ScrewClub`** folder (the one with `Assets`, `Packages`, `ProjectSettings`).
3. Make sure Unity Hub shows version **6000.3.29f1**, then open it. The first import takes a few minutes. Unity downloads the packages listed in `Packages/manifest.json` and creates the `Library` folder.
4. **If Unity asks to enable the new Input System backends and restart, click Yes.** The game supports both input systems, so clicking *No* also works.

## 2. Run the setup command (one time)
5. In the top menu choose **Screw Club > Set Up Project**.
   - It imports the TextMeshPro essentials, creates the Fredoka font asset, sets up URP with the 2D renderer, applies the picture and sound import settings, sets the player settings (BlueFeral / Screw Club / `com.blueferal.screwclub`, portrait, IL2CPP, ARM64), and creates `Assets/ScrewClub/Scenes/Main.unity` with the `GameRoot` prefab as the only scene in the build.
   - A window lists every step and any warning. The same list appears in the Console.
   - It is safe to run again at any time.
6. If the Console shows red compile errors, please send them to me exactly as shown. The scripts were checked here against stand-ins for Unity, not against Unity itself.

## 3. Play in the Editor
7. Open `Assets/ScrewClub/Scenes/Main.unity` (the setup leaves it open) and press **Play**.
8. In the Game view, pick a portrait resolution such as **1080x1920** or an iPhone/Android preset. Also try a tablet preset (e.g. 1536x2048) and a notched-phone preset.
9. Useful menu items:
   - **Screw Club > Play Level...**: jump straight into any level.
   - **Screw Club > Run Rule Tests**: the 18 rule tests (all must pass).
   - **Screw Club > Check Levels**: validates and solves all 30 levels.
   - **Screw Club > Reset Saved Progress**: start again from level 1.
   - **Window > General > Test Runner > EditMode > Run All**: the same tests in Unity's test runner.

## 4. Make a test build
- **Android:** *File > Build Profiles > Android > Switch Platform*, then *Build* (APK) or *Build And Run* with a phone connected. The setup already sets IL2CPP + ARM64 and Android 7.1 or newer (iOS 15 or newer); these are the lowest versions Unity 6.3 supports.
- **iOS:** switch to iOS and build. Open the generated Xcode project, choose your signing team and run on a device. The small haptics plugin (`Plugins/iOS/ScrewClubHaptics.mm`) is included automatically.

## Where things are
| Folder | What it holds |
|---|---|
| `Assets/ScrewClub/Scripts/Core` | Puzzle rules in plain C# (no Unity), with its own assembly `ScrewClub.Core` |
| `Assets/ScrewClub/Scripts/Game` | Board, pieces, animations, camera, effects, game flow |
| `Assets/ScrewClub/Scripts/UI` | All screens and pop-ups (built by code at start-up) |
| `Assets/ScrewClub/Scripts/Services` | Save file, audio, vibration, level loading, online connection points (local only) |
| `Assets/ScrewClub/Editor` | Set Up Project, import settings, helper menu |
| `Assets/ScrewClub/Resources/Levels` | `level_001.json` … `level_020.json` (levels are data, not code) |
| `Assets/ScrewClub/Resources/Art`, `Audio`, `Fonts` | Pictures, sounds, font |
| `Assets/ScrewClub/Tests/EditMode` | Unity Test Runner tests |
| `../Tools` | Level checker, art and sound generators, compile check (Windows, no Unity needed) |
| `../Docs` | These documents and the level report |

## Note on the interface
The screens and pop-ups are built by code when the game starts (`UIRoot.cs`, `Screens.cs`, `Popups.cs`) rather than stored as hand-made prefabs. That keeps manual setup to zero and lets the layout adapt to every screen. Sizes use a 1080x1920 reference with notch-safe areas.
