# Screw Club – Phase 3 known issues and honest test status

*2 Jan 2027, after the Phase 3 builds up to r31 and the release build r31. What was tested and how: `Docs/Phase3/Phase3_TestChecklist.md`.*

## What was tested
- On the realme RMX3782 (Android 15): every new screen (calendar, missions, Lucky Spin, Star Chest, Shop, Skins, Settings tabs, Delete Account), all five boosters with the buy window and Undo, the test-store Starter Pack purchase, and the Golden skin colour (fixed over r29–r31).
- **Release r31** on the same phone: installs over the test build and keeps the save, no test panel, the real Google Play store answers, the Level Map header is fixed, Golden screws and a Hint on level 30, 59.7 FPS.
- **58 of 58 automatic tests pass** on the final code. No exceptions in the log.
- **Server:** the setup script was run on 2 Jan 2027 with your admin token: **117 of 117 calls succeeded**, and products, items and levels 1–30 were read back. The retired Extra Time booster is switched off there.
- Not tested: the Redmi (not connected), a real payment, signed-in online features, iPhone.

## Known issues and limits
1. **The store products do not exist yet.** The release build reaches Google Play, but the Shop says "The shop's products are not set up in the store yet." Create the 9 products (`starter_pack`, `coins_600`, `coins_1800`, `coins_4000`, `coins_9000`, `coins_20000`, `remove_ads`, `handy_kit`, `pro_toolbox`) in Google Play Console and App Store Connect with exactly these ids. Then upload a build to a test track and buy with a licence-test account to check a real payment, a paid-but-unfinished purchase and Restore Purchases.
2. **Before release, set `allow_sandbox` to false** in the server's `iap` config (the setup script leaves sandbox receipts allowed for testing).
3. **Deleting the online account** needs a Game Platform address that does not exist yet. Delete Account clears everything on the phone and signs out; the calling point `OnlineSync.DeleteOnlineAccount` is ready (`Docs/BackendHandover.md`).
4. **Hint on level 30 thinks for about 7 seconds** on the realme (the search for a winning line is largest there). It then works and is only used up when shown. Slower phones will wait longer; if that feels too long, the level's saved solution could be used when the player has not moved yet.
5. **The "+30 coins" note from a mission claim briefly covers the Star Chest's "3/15 stars" line** when you switch to the Chest tab at once. Cosmetic.
6. **No ads:** only the calling points exist (`AdHooks.cs`). The interstitial rules (from level 20, every 3rd win, never after Remove Ads) can only be checked once your ad developer connects the ads.
7. **Day 7 of the calendar and opening a full Star Chest** were checked by automatic tests, not on the phone (that needs 7 days or 15 more stars).
8. **Save upgrade from version 3 to 4** has no automatic test. On the phone the save kept its progress through every Phase 3 build.
9. **Difficulty (still from Phase 2):** whether level 30 is too big a jump can only be judged by real players.
10. **Still from earlier phases:** placeholder sounds; online features (sign-in, cloud save, receipt check) are in the code but were not tried on a phone while signed in.

## Still needs hardware or people we do not have here
- **The Redmi Note 9 Pro** (the older, slower phone): not connected for Phase 3. When it is plugged in with USB debugging allowed, the release build and the Hint time on level 30 should be tried there.
- **Google Play Console / App Store Connect access** for the products (issue 1).
- **Human players** for the difficulty curve, **an iPhone**, **a real tablet** and **a listen with the volume up**.
