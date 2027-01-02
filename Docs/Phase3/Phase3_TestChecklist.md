# Screw Club – Phase 3 test checklist and test report

*2 Jan 2027. Phase 3 = rewards, shop, purchases, skins and the four new boosters (`Docs/Phase3/Phase3_ChangeList.md`). Known issues: `Docs/Phase3/Phase3_KnownIssues.md`.*

Legend: ✅ pass · ❌ fail · ⚠️ pass with a note / partly tested · ⬜ not tested (reason given)

| | |
|---|---|
| Phone | realme **RMX3782** (Android 15, 1080×2400), driven over USB with `adb`. Before every tap the script checked that Screw Club was the app in front. **The Redmi Note 9 Pro was not connected for Phase 3** (it did not show on USB at all on 2 Jan). The tablet emulator was used once, on r28 (it showed the Golden skin as cream, fixed later). |
| Builds | Development builds up to **r31** (final: `Builds/Android/ScrewClub_dev_r31.apk`) and release builds **r28** and **r31** (final: `Builds/Android/ScrewClub_release_r31.apk`, 45 MB, ARM64 only, 0 errors). Unity 6000.3.29f1. No scripts changed after r31. |
| Automated tests | EditMode: **58 passed, 0 failed** (12 new for Phase 3), run on the final r31 code (`Builds/logs/editmode_results_r31.xml`). |
| Log | No exceptions or errors from the game in the release r31 run. |
| Server | `Tools/Backend/seed_screw_club.py` run against the BlueFeral server on 2 Jan 2027 with your admin token: **117 of 117 calls succeeded**. Read back: 9 products, 5 boosters + 18 skins, levels 1–30. The old *Extra Time* booster left from the first setup was switched off (status `disabled`). |
| Screenshots | `Docs/Phase3/TestShots_2027-01-02/` (names in **[brackets]**). |
| Phone left as found | The test save was backed up (`Builds/phone_save_backup_2027-01-02/`) before the release test. Afterwards dev r31 was put back with the Golden-skin save (38,233 coins, level 30), checked by opening the game. |

## What was tested

### 1. Home buttons and red dots
| Check | Result |
|---|---|
| Shop, Skins, Map, Missions, Daily open real screens | ✅ **[E01] [E02] [E03] [E05] [E09]** |
| Red dots: Shop (Starter Pack not bought), Missions (count), Daily (not claimed) on a fresh save | ✅ **[E01]** |
| Dots change on a new day (Pretend next day): Skins "!" when a skin is affordable, Missions 1, Daily 1 | ✅ **[E10]** |
| Shop dot gone once the Starter Pack is bought; Daily dot gone after claiming | ✅ **[E10] [E12] [R2]** |

### 2. 7-day calendar
| Check | Result |
|---|---|
| Day 1 claim: 50 coins, tick, "Next reward in 13 h 38 min" | ✅ Coins 50 → 100 **[E01]** |
| Day 2 on the next day: 2 Undo, then "Next: 80 coins" | ✅ **[E12]** |
| One claim per day, missing days never resets, day 7 gives Emerald once then 300 coins | ⚠️ Automatic tests only (`DailyClaimOncePerDayAndMissingDaysNeverReset`, `DaySevenGivesTheRareSkinOnceThenCoins`, `DaysBetweenHandlesMonthAndYearEnds`); day 7 not reached on the phone |

### 3. Missions, Lucky Spin, Star Chest
| Check | Result |
|---|---|
| 3 missions, progress bars, Claim pays (+30 coins), "New missions in …" | ✅ **[E08]** |
| Lucky Spin: wheel turns, prize window (20 coins), "Next free spin in …" | ✅ **[E02]** |
| Spin chances | ✅ Automatic test `SpinPicksEveryPrizeByWeight` |
| Star Chest: progress (3/15 stars) and what is inside | ✅ **[E08]** ⚠️ Opening a full chest only in the automatic test `StarChestEveryFifteenStars`. The "+30 coins" note from a mission claim briefly covers the chest's "3/15 stars" line (cosmetic). |

### 4. Shop
| Check | Result |
|---|---|
| Coins tab: Starter Pack + 5 coin packs, guide prices | ✅ **[E03]** |
| Boosters tab: what each does, how many, coin price (40/60/100/150/80) | ✅ **[E04]** |
| Bundles tab: Remove Ads, Handy Kit, Pro Toolbox; Restore Purchases button | ✅ **[E04]** |
| Product ids and contents match decision 7 | ✅ Automatic test `ShopProductsMatchDecisionSeven`; same 9 ids on the server |

### 5. Purchases
| Check | Result |
|---|---|
| Development build: red "TEST STORE: nothing is charged" | ✅ **[E03] [E04]** |
| Test purchase of the Starter Pack: contents given (120 → 1,620 coins, 3 of every booster, Golden skin), pack then hidden | ✅ **[E03] [E05]** |
| Release build uses the real Google Play store, no TEST STORE text | ✅ r31: the store answers and the Shop says "The shop's products are not set up in the store yet." Tapping a price shows the same message; nothing breaks **[R2]** |
| Remove Ads shows "Owned" once bought | ✅ Release r31 **[R2]** (bought with the test store earlier) |
| A real payment, a paid-but-unfinished purchase, Restore Purchases against the store | ⬜ Needs the 9 products in Google Play Console and a licence-test account (known issue 1) |
| Receipt sent to the server when signed in | ⬜ Not signed in during the tests |

### 6. Skins
| Check | Result |
|---|---|
| 4 tabs, prices, "In use", Golden unlocked by the Starter Pack, Emerald "Day 7 chest" | ✅ **[E05]** |
| Not enough coins → "Not enough coins" | ✅ **[E12]** |
| **Golden screws look gold, not like Brass or Steel** | ✅ r31 on the realme **[E14] [E15] [R3]**. E14 compares r29 (khaki, close to Brass), r30 (pale, slot washed out) and r31 (warm gold, dark cross slot). r28 on the emulator showed cream. |
| Golden in the release build (level 30) | ✅ **[R3]** |

### 7. Boosters
| Check | Result |
|---|---|
| Hint: "Thinking…", then the hand points at the move; count goes down | ✅ **[E06]**; release r31 level 30 **[R3]** ⚠️ about 7 s of "Thinking…" on level 30 (known issue 4) |
| Extra Hole: "New hole added!" on a free spot | ✅ **[E06]**; automatic test on all 30 levels |
| Hammer: gold card, tip "Tap a plank to smash it…", tapping the card again cancels (nothing used) | ✅ **[E06]** |
| Hammer smashes a plank; Remove Screw takes a screw, its plank falls | ✅ **[E07]** |
| Undo takes a booster's effect back: two Undos bring back the plank Remove Screw dropped, then the plank the Hammer smashed (Undo 6 → 4). The used Hammer and Remove Screw are not refunded, as designed | ✅ **[E07]** |
| None left → buy window "Buy 1 for 150" (1,610 → 1,460 coins, Hammer x1) | ✅ **[E11]** |
| Boosters off in levels 1–3, no level needs a booster | ⚠️ Automatic tests (`HammerDropsThePlankAndLevelsStayWinnable`, `HintIsTheFirstMoveOfAWinningLine`, level checker); not tried on the phone |

### 8. Settings
| Check | Result |
|---|---|
| Game / Account / Help tabs, Restore Purchases, Delete Account, How to Play with all 5 boosters, version | ✅ **[E09]** |
| Delete Account asks first, then starts fresh (50 coins, level 1) | ✅ **[E13]** |
| Privacy Policy / Terms open the web pages | ⬜ Not tapped (would open the phone's browser) |

### 9. Ad calling points
| Check | Result |
|---|---|
| No ad button anywhere while no ads are connected | ✅ No ad button seen on any screen |
| Interstitial after a win from level 20, every 3rd win, never after Remove Ads | ⬜ No ad code yet (by design) |

### 10. Clubhouse
| Check | Result |
|---|---|
| Garden Fence → … → Birdhouse built, "Clubhouse complete!" | ✅ **[E10]** |

### 11. Save version 4
| Check | Result |
|---|---|
| An old save (Phase 2) upgrades without losing progress | ⚠️ The phone's save carried its 30 levels, 90 stars and coins through every build from r28 to r31 and release r31. No automatic test covers it. |

### 12. Release build (r31)
| Check | Result |
|---|---|
| Installs over the test build, keeps the save, no "Development Build" label | ✅ **[R2]** |
| Hidden test panel does not open (5 taps on the logo) | ✅ **[R2]** |
| Level Map header spans the whole width (it was a box at the top left in release r28) | ✅ **[R0]** (before) **[R2]** (after) |
| Frame rate in level 30 | ✅ 59.7 FPS (short 2 s sample, worst frame 33 ms) |
