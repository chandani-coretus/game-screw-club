# Screw Club – art and audio: what is final, what is a placeholder

All pictures and sounds were made by code for this project (`Tools/ArtGen`, `Tools/AudioGen`), so nothing is copied from other games.
To replace a file, keep the **same file name, format and size** and put it in the same folder. Unity reapplies the import settings (size on screen, 9-slice borders, compression) automatically.

Folder for pictures: `ScrewClub/Assets/ScrewClub/Resources/Art/` (PNG with transparency)
Folder for sounds: `ScrewClub/Assets/ScrewClub/Resources/Audio/` (WAV, or OGG with the same name)


## Phase 1 update (30 Dec 2026)
- **No longer needed:** `mascot_maple.png` and `clubhouse.png` (Home and gameplay now use the code-built 3D clubhouse and 3D Maple). The old files stay in the project but are no longer shown on Home.
- **Done and suitable for release (an artist may polish them):**
  - `logo.png`, `logo_noscrews.png`, `logo_screw.png`: logo B and its splash animation parts (`Tools/LogoGen`, `final` mode).
  - `app_icon.png`: 1024 x 1024, no text, no transparency.
  - The 62 glossy interface pictures `ui_*.png` and `ic_*.png` (buttons, pills, cards, tray, popup, ribbon, badges, and icons for the boosters, menu and settings), plus `fx_z.png` (`Tools/ArtGen`, group `ui3d`).
  - 3D textures in `Resources/Textures/`: `wood_grain`, `board_wood`, `wall_teal`, `screw_head`, `log_end`, `club_sign` (`Tools/ArtGen`, group `tex`).
- **Still placeholders:** all sounds. A studio logo for the splash is optional (send a PNG and it replaces the "BlueFeral" text).
- **Fonts:** Lilita One for titles and numbers (SIL Open Font License, `Resources/Fonts/LilitaOne-Regular.ttf`) and Fredoka Bold for body text.

## Placeholders that need a final version
| File | Size (px) | What is needed |
|---|---|---|
| `mascot_maple.png` | 512 x 640 | Club mascot "Maple", a friendly beaver in a hard hat, full body, transparent background. Shown on Home and celebrating on Level Complete. Stage 3 adds more club members in the same style |
| `clubhouse.png` | 1024 x 800 | The club's wooden treehouse workshop as seen on Home. Stage 3 needs build stages of it (same size), e.g. `clubhouse_1.png` … `clubhouse_5.png` |
| `app_icon.png` | 1024 x 1024 | Store icon: square, no transparency, no rounded corners (the stores round them) |
| All sounds below | – | Current sounds are simple synthesised placeholders that work, but a sound designer should replace them |

## Sounds (placeholders; mono, 44.1 kHz suggested)
| File | Length now | What it should sound like |
|---|---|---|
| `sfx_screw_out.wav` | 0.5 s | Metal screw unscrewing from wood, light squeak |
| `sfx_screw_in.wav` | 0.55 s | Screw tightening into wood, ends with a firm click |
| `sfx_tap_blocked.wav` | 0.18 s | Soft dull "nope" knock |
| `sfx_creak.wav` | 0.8 s | Wooden plank creaking as it swings |
| `sfx_thud.wav` | 0.55 s | Wooden plank landing with a thud |
| `sfx_whoosh.wav` | 0.42 s | Short air whoosh |
| `sfx_spark.wav` | 0.15 s | Tiny metal sparkle |
| `sfx_button.wav` | 0.18 s | Chunky wooden button press |
| `sfx_popup.wav` | 0.22 s | Soft "pop" as a window opens |
| `sfx_combo.wav` | 1.1 s | Cheerful rising chime (the game raises its pitch for bigger combos) |
| `sfx_star.wav` | 0.7 s | Bright star "ding" (pitch raised for each star) |
| `sfx_coin.wav` | 0.45 s | Coin clink |
| `sfx_win.wav` | 2.2 s | Short happy win jingle |
| `sfx_tick.wav` | 0.06 s | *Not used since Phase 2 (no timers). Not needed from the sound designer* |
| `sfx_time_up.wav` | 1.2 s | *Not used since Phase 2 (no timers). Not needed from the sound designer* |
| `music_home.wav` | 40 s loop | Warm, cosy acoustic loop for Home (seamless loop) |
| `music_game.wav` | 46 s loop | Soft, calm puzzle-thinking loop (seamless loop). Longer loops (1–2 min, OGG) are welcome |

## Made here and suitable for release (an artist may still polish them)
| Files | Size (px) | Notes |
|---|---|---|
| `plank_0` … `plank_5.png` | 384 x 96 | Six wood tones (birch, oak, cherry, maple, walnut, teak). Round ends 48 px wide are kept when stretched |
| `plank_shadow.png` | 384 x 128 | Soft shadow under planks |
| `plank_hole.png`, `board_hole.png` | 64 x 64 | Holes in planks and in the board |
| `hole_glow.png` | 96 x 96 | White ring, tinted green/red by the game |
| `screw_head.png`, `screw_shadow.png` | 128 x 128 | Shiny cross-head screw and its shadow |
| `screw_thread.png` | 48 x 128 | Screw thread shown while a screw is lifted |
| `board.png` | 256 x 256 | Dark wooden board with frame (9-slice border 72 px) |
| `bg_workshop.png`, `bg_home.png` | 1080 x 1920 | Forest workshop backgrounds (game, home) |
| `logo.png` | 1024 x 600 | Carved "Screw Club" sign with metal screw and "Wood Puzzle" |
| `btn_green/orange/blue/red/wood.png` (+ `_pressed`) | 256 x 176 | Wide buttons, 9-slice (left/right 60, top 56, bottom 72) |
| `btn_round_green/wood/blue/red.png` (+ `_pressed`) | 176 x 184 | Round icon buttons |
| `panel_wood.png` | 320 x 320 | Window frame (9-slice 96) |
| `panel_paper.png` | 192 x 192 | Paper inside windows (9-slice 56) |
| `ribbon.png` | 640 x 176 | Title ribbon (9-slice left/right 150) |
| `counter_pill.png` | 240 x 96 | Counter background (9-slice 48) |
| `star_big_full.png`, `star_big_empty.png` | 256 x 256 | Level Complete stars |
| `icon_*.png` | 128 x 128 | Coin, star, wood, pause, play, next, back, home, restart, close, check, sound on/off, music on/off, vibrate, settings, clock, lock, hand |
| `fx_spark.png` 32, `fx_dust.png` 64, `fx_glow.png` 128, `fx_confetti.png` 24 x 36 | – | Particle images (white; the game colours them) |
| `white.png` 8 x 8, `vignette.png` 256 | – | Helpers |

## Font
Fredoka Bold (SIL Open Font License), `Resources/Fonts/Fredoka-Bold.ttf`.
