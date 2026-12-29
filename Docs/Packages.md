# Screw Club – packages used (all free, from Unity)

No paid plugins and no third-party code. Everything below is a standard Unity package listed in `ScrewClub/Packages/manifest.json`.

| Package | Version | Why |
|---|---|---|
| Universal Render Pipeline (`com.unity.render-pipelines.universal`) | 17.3.0 | Unity's current mobile-friendly renderer, used with its 2D renderer for sprites |
| Unity UI (`com.unity.ugui`) | 2.0.0 | Buttons, pop-ups and screens, plus **TextMeshPro** (included in this package) for sharp, outlined lettering |
| Input System (`com.unity.inputsystem`) | 1.20.2 | Touch and the Android back button. The code also works with the old input system |
| 2D Sprite (`com.unity.2d.sprite`) | 1.0.0 | Sprite Editor, so an artist can adjust 9-slice borders on final art |
| Test Framework (`com.unity.test-framework`) | 1.6.0 | Runs the rule and level tests inside Unity (Test Runner) |
| Built-in modules (`com.unity.modules.*`) | 1.0.0 | Audio, particles (sparks and dust), UI, JSON save files, Android vibration (androidjni), 2D physics (needed by the 2D renderer), animation, web requests (kept for future online features) |

## Made in-house instead of using plugins
- **Animations:** small tween helper (`Scripts/Game/Tween.cs`) instead of DOTween
- **Vibration:** Android system vibrator plus a 15-line iOS plugin (`Plugins/iOS/ScrewClubHaptics.mm`)
- **Level files:** small JSON reader in the rules code (`Scripts/Core/Json.cs`), so levels can be checked without Unity

## Font
**Fredoka** (Bold and SemiBold) by the Fredoka project authors, under the **SIL Open Font License 1.1** (free for commercial games; the licence text is in `Resources/Fonts/OFL.txt`).

## Tools outside Unity (Windows, no install needed)
`Tools/` contains the level checker and the art, sound and compile-check tools. They are built with the C# compiler that ships with Windows (`Tools/build_tools.ps1`). They are not part of the game.
