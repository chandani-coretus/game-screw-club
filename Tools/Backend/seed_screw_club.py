#!/usr/bin/env python3
"""Registers and configures Screw Club on the BlueFeral Game Platform (admin API).

Safe to run again: every call is a create-or-update (PUT), except game creation, which is
skipped when the game already exists.

    ADMIN_TOKEN=<admin access token> python3 Tools/Backend/seed_screw_club.py   (game id: screw_club) [--activate]

The token comes from POST /api/v1/admin/auth/login and lasts about 8 hours.
This script holds NO secrets. Store credentials (Apple .p8 keys, Google Play service account)
are uploaded separately with PUT /admin/games/screw_club/platforms/{platform}/credentials.
"""
import json
import os
import sys
import urllib.error
import urllib.request

API = os.environ.get("API_BASE", "https://www.blueferal.com/api/v1")
GAME = "screw_club"
BUNDLE = "com.blueferal.screwclub"
LEVELS_DIR = os.path.join(os.path.dirname(__file__), "..", "..", "ScrewClub", "Assets", "ScrewClub", "Resources", "Levels")

GOOGLE_WEB = "157104283296-enu4i6iido3ashrbu4p20t6mhphcl14b.apps.googleusercontent.com"
GOOGLE_ANDROID = "157104283296-mu3c2jpkaacamk55o6ra2d43er0ke14r.apps.googleusercontent.com"
GOOGLE_IOS = "157104283296-hmqsd9t0kr7th9cj60sg3qb375vmvjd9.apps.googleusercontent.com"

TOKEN = os.environ.get("ADMIN_TOKEN", "")
failures = []


def call(method, path, body=None, ok_codes=(200, 201)):
    req = urllib.request.Request(API + "/admin" + path, method=method,
                                 data=None if body is None else json.dumps(body).encode(),
                                 headers={"Authorization": "Bearer " + TOKEN, "Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=30) as r:
            code, text = r.status, r.read().decode()
    except urllib.error.HTTPError as e:
        code, text = e.code, e.read().decode()
    good = code in ok_codes
    print(("OK  " if good else "ERR ") + method + " " + path + " -> " + str(code) + ("" if good else " " + text[:400]))
    if not good:
        failures.append((method, path, code, text[:400]))
    return code, text


KEY_FIELDS = ("code", "item_key", "level_key", "leaderboard_key", "achievement_key", "reward_key", "product_key", "challenge_key")


def put_content(resource, key, fields):
    # the key travels in the URL; the API rejects it as an "unknown field" in the body
    fields = {k: v for k, v in fields.items() if k not in KEY_FIELDS}
    call("PUT", "/games/%s/content/%s/%s" % (GAME, resource, key), fields)


def main():
    if not TOKEN:
        sys.exit("Set ADMIN_TOKEN first.")

    # 1. game
    code, _ = call("GET", "/games/" + GAME, ok_codes=(200, 404))
    if code == 404:
        call("POST", "/games", {"slug": GAME, "name": "Screw Club", "timezone": "UTC", "default_locale": "en", "icon_url": "",
                                "description": "Wood screw puzzle: move the screws in the right order so every plank falls. Store title: Screw Club: Wood Puzzle."})

    # 2. platforms (store ids only; credentials are uploaded separately)
    call("PUT", "/games/%s/platforms/android" % GAME, {"bundle_id": BUNDLE, "enabled": True, "store_url": "", "settings": {},
                                                       "google_client_ids": [GOOGLE_WEB, GOOGLE_ANDROID], "apple_audiences": []})
    call("PUT", "/games/%s/platforms/ios" % GAME, {"bundle_id": BUNDLE, "enabled": True, "store_url": "", "settings": {},
                                                   "google_client_ids": [GOOGLE_IOS], "apple_audiences": [BUNDLE]})

    # 3. server-only configs
    cfg = "/games/%s/configs/" % GAME
    call("PUT", cfg + "auth", {"scope": "server", "description": "Sign-in providers", "value": {
        "email": {"enabled": True, "otp_length": 6, "max_attempts": 5, "otp_ttl_seconds": 300, "max_codes_per_hour": 5,
                  "registration_policy": "auto", "resend_cooldown_seconds": 60},
        "google": {"enabled": True}, "apple": {"enabled": True, "require_nonce": True}, "auto_link_verified_email": True}})
    call("PUT", cfg + "iap", {"scope": "server", "description": "Purchase policy (sandbox allowed while testing; set false for release)",
                              "value": {"allow_sandbox": True, "refund_policy": "clawback", "require_account_binding": True}})
    # Highest reward of one level (Phase 2): a hard level with 3 stars pays 50 coins and 40 logs, plus up to 10 coins
    # of win-streak bonus = 60 coins (Scoring.CoinsFor / WoodFor / StreakBonus).
    call("PUT", cfg + "economy", {"scope": "server", "description": "Earn rules", "value": {"earn_rules": {
        "level_win": {"currency": "coins", "daily_cap": 3000, "max_amount": 70},
        "level_wood": {"currency": "wood", "daily_cap": 4000, "max_amount": 60},
        # Phase 3 (the game pays these itself and keeps them in the save; the rules are the server's limits):
        # day 7 of the calendar = 200 coins, or 500 once the Emerald skin is owned; day 4 = 40 logs
        "daily_reward": {"currency": "coins", "daily_cap": 500, "max_amount": 500},
        "daily_reward_wood": {"currency": "wood", "daily_cap": 40, "max_amount": 40},
        # 3 daily missions of 20-40 coins; one free Lucky Spin (at most 150 coins or 30 logs); star chest 60 coins
        "mission": {"currency": "coins", "daily_cap": 120, "max_amount": 40},
        "lucky_spin": {"currency": "coins", "daily_cap": 150, "max_amount": 150},
        "lucky_spin_wood": {"currency": "wood", "daily_cap": 30, "max_amount": 30},
        "star_chest": {"currency": "coins", "daily_cap": 600, "max_amount": 60}}}})
    call("PUT", cfg + "ads_rewards", {"scope": "server", "description": "Rewarded ads (placeholders only for now)",
                                      "value": {"placements": {}, "ssv_required": False}})
    # client configs (sent to the game by GET /game/config and /game/remote-config)
    call("PUT", cfg + "gameplay", {"scope": "client", "description": "Remote settings read by the game", "value": {
        "ads_enabled": False, "starting_coins": 50,
        "free_boosters": 3, "cloud_save_enabled": True, "leaderboards_enabled": True}})

    # 4. economy content
    put_content("currencies", "coins", {"code": "coins", "name": "Coins", "status": "active", "is_premium": False,
                                        "sort_order": 1, "max_balance": 10000000, "initial_balance": 50})
    put_content("currencies", "wood", {"code": "wood", "name": "Wood", "status": "active", "is_premium": False,
                                       "sort_order": 2, "max_balance": 10000000, "initial_balance": 0})
    # prices decided 1 Jan 2027 (Docs/Phase1/Phase1_Decisions.md); Remove Screw replaces Extra Time (no timers)
    boosters = [("undo", "Undo", 40), ("hint", "Hint", 60), ("remove_screw", "Remove Screw", 80),
                ("extra_hole", "Extra Hole", 100), ("hammer", "Hammer", 150)]
    for i, (key, name, price) in enumerate(boosters):
        put_content("items", "booster." + key, {"item_key": "booster." + key, "name": name, "item_type": "consumable",
                                                "price": {"amount": price, "currency": "coins"}, "status": "active",
                                                "effects": [], "metadata": {"kind": "booster"}, "max_stack": 99, "sort_order": i + 1})
    # Extra Time (seeded before 1 Jan 2027) no longer exists in the game: keep the row, but switch it off
    put_content("items", "booster.extra_time", {"name": "Extra Time (retired)", "item_type": "consumable", "status": "disabled",
                                                "price": {"amount": 100, "currency": "coins"}, "effects": [],
                                                "metadata": {"kind": "booster", "retired": True}, "max_stack": 99, "sort_order": 99})

    # skins (Phase 3): looks only, bought once with coins; Golden comes with the Starter Pack, Emerald from the day 7 chest
    skins = [("screw_steel", "Steel Screws", 0), ("screw_brass", "Brass Screws", 400), ("screw_copper", "Copper Screws", 600),
             ("screw_black", "Black Iron Screws", 800), ("screw_ruby", "Ruby Screws", 1200), ("screw_golden", "Golden Screws", 0),
             ("screw_emerald", "Emerald Screws", 0), ("wood_maple", "Maple Frame", 0), ("wood_oak", "Oak Frame", 800),
             ("wood_cherry", "Cherry Frame", 800), ("wood_pine", "Pine Frame", 800), ("board_walnut", "Walnut Board", 0),
             ("board_birch", "Birch Board", 1500), ("board_ebony", "Ebony Board", 1500), ("outfit_yellow", "Yellow Hard Hat", 0),
             ("outfit_red", "Red Hard Hat", 2000), ("outfit_blue", "Blue Hard Hat", 2000), ("outfit_green", "Green Hard Hat", 2000)]
    for i, (key, name, price) in enumerate(skins):
        fields = {"name": name, "item_type": "durable", "status": "active", "effects": [], "max_stack": 1,
                  "metadata": {"kind": "skin", "group": key.split("_")[0]}, "sort_order": 100 + i}
        if price > 0:
            fields["price"] = {"amount": price, "currency": "coins"}
        put_content("items", "skin." + key, fields)

    # store products (decision 7, 1 Jan 2027): the same ids in Google Play, the App Store and here, or the receipt check
    # (/iap/purchase/verify) cannot match them. Guide prices in USD; the stores set the local prices.
    def boosters_of(undo=0, hint=0, extra_hole=0, hammer=0, remove_screw=0):
        out = []
        for code, n in (("undo", undo), ("hint", hint), ("extra_hole", extra_hole), ("hammer", hammer), ("remove_screw", remove_screw)):
            if n:
                out.append({"type": "item", "code": "booster." + code, "amount": n})
        return out
    coins = lambda n: [{"type": "currency", "code": "coins", "amount": n}]
    products = [
        ("starter_pack", "Starter Pack", "non_consumable", "bundles", 1.99,
         coins(1500) + boosters_of(3, 3, 3, 3, 3) + [{"type": "item", "code": "skin.screw_golden", "amount": 1}], "starter_pack"),
        ("coins_600", "Pile of Coins", "consumable", "coins", 0.99, coins(600), None),
        ("coins_1800", "Bag of Coins", "consumable", "coins", 2.99, coins(1800), None),
        ("coins_4000", "Sack of Coins", "consumable", "coins", 5.99, coins(4000), None),
        ("coins_9000", "Chest of Coins", "consumable", "coins", 11.99, coins(9000), None),
        ("coins_20000", "Vault of Coins", "consumable", "coins", 24.99, coins(20000), None),
        ("remove_ads", "Remove Ads", "non_consumable", "bundles", 3.99,
         coins(500) + [{"type": "entitlement", "code": "remove_ads"}], "remove_ads"),
        ("handy_kit", "Handy Kit", "consumable", "bundles", 2.99, boosters_of(5, 5, 2, 2, 0), None),
        ("pro_toolbox", "Pro Toolbox", "consumable", "bundles", 6.99, boosters_of(15, 10, 5, 5, 5), None),
    ]
    for i, (key, name, ptype, cat, usd, grants, entitlement) in enumerate(products):
        fields = {"name": name, "product_type": ptype, "category": cat, "google_product_id": key, "apple_product_id": key,
                  "reference_price_micros": int(round(usd * 1000000)), "reference_currency": "USD", "grants": grants,
                  "platforms": ["android", "ios"], "status": "active", "sort_order": i + 1}
        if entitlement:
            fields["entitlement_key"] = entitlement
        put_content("products", key, fields)

    # 5. levels 1-300 (one row per level file) and their published configuration; every 10th is a hard level (no timer)
    files = sorted(f for f in os.listdir(LEVELS_DIR) if f.startswith("level_") and f.endswith(".json"))
    for f in files:
        with open(os.path.join(LEVELS_DIR, f)) as fh:
            L = json.load(fh)
        key = f[:-5]
        put_content("levels", key, {"level_key": key, "name": "Level %d" % L["id"], "number": L["id"], "status": "active",
                                    "chapter": "c%02d" % L.get("chapter", 1), "unlock_rule": {}})
        call("POST", "/games/%s/content/levels/%s/configs" % (GAME, key), {
            "config": {"hard": bool(L.get("hard")), "par_moves": L.get("solution", {}).get("moves", 0),
                       "name": L.get("name", ""), "difficulty": L.get("difficulty", 0),
                       # Phase 4 pieces in this level (for reports; the game reads its own level files)
                       "locks": sum(1 for sc in L["screws"] if isinstance(sc, dict) and sc.get("kind") == "locked"),
                       "rusty": sum(1 for sc in L["screws"] if isinstance(sc, dict) and sc.get("kind") == "rusty"),
                       "chains": len(L.get("chains", []))},
            "limits": {},
            "rewards": {"multiplier": 2.5} if L.get("hard") else {}})

    # 6. leaderboards, achievements, rewards
    put_content("leaderboards", "total_stars", {"leaderboard_key": "total_stars", "name": "Total stars", "status": "active",
                                                "min_score": 0, "max_score": 900, "sort_order": "desc", "aggregation": "best", "reset_period": "none"})
    put_content("leaderboards", "levels_completed", {"leaderboard_key": "levels_completed", "name": "Levels completed", "status": "active",
                                                     "min_score": 0, "max_score": 300, "sort_order": "desc", "aggregation": "best", "reset_period": "none"})
    for i, (key, name, desc, target) in enumerate([
            ("first_plank", "First Drop", "Finish your first level", 1),
            ("tutorial_done", "Apprentice", "Finish the three tutorial levels", 3),
            ("chapter_01", "Workshop Basics", "Finish levels 1-30", 30)] + [
            # Phase 4: one achievement per chapter (names as on the Level Map)
            ("chapter_%02d" % c, name, "Finish levels 1-%d" % (30 * c), 30 * c) for c, name in [
                (2, "Pine Hollow"), (3, "Lock and Key"), (4, "Sawmill Steps"), (5, "Rusty Ridge"), (6, "Chain Bridge"),
                (7, "Maple Grove"), (8, "Timber Falls"), (9, "Knot Garden"), (10, "Master Bench")]]):
        put_content("achievements", key, {"achievement_key": key, "name": name, "description": desc, "metric": "levels_completed",
                                          "target": target, "hidden": False, "status": "active", "sort_order": i + 1,
                                          "grants": [{"type": "currency", "code": "coins", "amount": 25}]})
    put_content("rewards", "daily_login", {"reward_key": "daily_login", "name": "Daily reward", "reward_type": "daily", "status": "active",
                                           "grants": [], "cooldown_seconds": 0, "starts_at": None, "ends_at": None,
                                           # the game's 7-day calendar (Phase 3): missing days never resets it (3650 = never)
                                           "schedule": {"reset_streak_after_missed_days": 3650, "cycle": [
                                               coins(50), boosters_of(undo=2), coins(80),
                                               [{"type": "currency", "code": "wood", "amount": 40}] + boosters_of(hint=1),
                                               coins(120), boosters_of(extra_hole=1, remove_screw=1),
                                               coins(200) + boosters_of(hammer=1) + [{"type": "item", "code": "skin.screw_emerald", "amount": 1}]]}})

    # 7. feature flags and client version gate
    for key, on in [("leaderboards", True), ("achievements", True), ("daily_rewards", True), ("notifications", False),
                    ("ad_rewards", False), ("challenges", False), ("liveops", False)]:
        call("PUT", "/games/%s/features/%s" % (GAME, key), {"enabled": on, "rollout_percent": 100, "platforms": [],
                                                           "min_client_version": "", "config": {}})
    for platform in ("android", "ios"):
        call("PUT", "/games/%s/versions" % GAME, {"platform": platform, "version": "0.1.0", "min_supported_version": "0.1.0",
                                                  "force_update": False, "status": "active", "release_notes": "Phase 3 test build"})

    if "--activate" in sys.argv:
        call("POST", "/games/%s/status" % GAME, {"status": "active"})

    print("\n%d call(s) failed." % len(failures) if failures else "\nAll calls succeeded.")
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main()
