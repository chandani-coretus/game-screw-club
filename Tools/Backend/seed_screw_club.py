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
BUNDLE = "com.blueferal.skrewclub"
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
    # Highest reward of one level: 35 coins, 44 wood (Scoring.CoinsFor / WoodFor).
    call("PUT", cfg + "economy", {"scope": "server", "description": "Earn rules", "value": {"earn_rules": {
        "level_win": {"currency": "coins", "daily_cap": 3000, "max_amount": 50},
        "level_wood": {"currency": "wood", "daily_cap": 4000, "max_amount": 60},
        "daily_reward": {"currency": "coins", "daily_cap": 100, "max_amount": 100}}}})
    call("PUT", cfg + "ads_rewards", {"scope": "server", "description": "Rewarded ads (placeholders only for now)",
                                      "value": {"placements": {}, "ssv_required": False}})
    # client configs (sent to the game by GET /game/config and /game/remote-config)
    call("PUT", cfg + "gameplay", {"scope": "client", "description": "Remote settings read by the game", "value": {
        "ads_enabled": False, "daily_reward_coins": 25, "booster_price_coins": 100, "starting_coins": 50,
        "free_boosters": 3, "extra_time_seconds": 30, "cloud_save_enabled": True, "leaderboards_enabled": True}})

    # 4. economy content
    put_content("currencies", "coins", {"code": "coins", "name": "Coins", "status": "active", "is_premium": False,
                                        "sort_order": 1, "max_balance": 10000000, "initial_balance": 50})
    put_content("currencies", "wood", {"code": "wood", "name": "Wood", "status": "active", "is_premium": False,
                                       "sort_order": 2, "max_balance": 10000000, "initial_balance": 0})
    boosters = [("undo", "Undo"), ("extra_hole", "Extra Hole"), ("hammer", "Hammer"), ("hint", "Hint"), ("extra_time", "Extra Time")]
    for i, (key, name) in enumerate(boosters):
        put_content("items", "booster." + key, {"item_key": "booster." + key, "name": name, "item_type": "consumable",
                                                "price": {"amount": 100, "currency": "coins"}, "status": "active",
                                                "effects": [], "metadata": {"kind": "booster"}, "max_stack": 99, "sort_order": i + 1})

    # 5. levels 1-20 (one row per level file) and their published configuration
    files = sorted(f for f in os.listdir(LEVELS_DIR) if f.startswith("level_") and f.endswith(".json"))
    for f in files:
        with open(os.path.join(LEVELS_DIR, f)) as fh:
            L = json.load(fh)
        key = f[:-5]
        put_content("levels", key, {"level_key": key, "name": "Level %d" % L["id"], "number": L["id"], "status": "active",
                                    "chapter": "c%02d" % L.get("chapter", 1), "unlock_rule": {}})
        call("POST", "/games/%s/content/levels/%s/configs" % (GAME, key), {
            "config": {"challenge": bool(L.get("challenge")), "time_limit": L.get("timeLimit", 0),
                       "par_moves": L.get("solution", {}).get("moves", 0), "name": L.get("name", "")},
            "limits": {"time_limit_seconds": L.get("timeLimit", 0)} if L.get("challenge") else {},
            "rewards": {}})

    # 6. leaderboards, achievements, rewards
    put_content("leaderboards", "total_stars", {"leaderboard_key": "total_stars", "name": "Total stars", "status": "active",
                                                "min_score": 0, "max_score": 900, "sort_order": "desc", "aggregation": "best", "reset_period": "none"})
    put_content("leaderboards", "levels_completed", {"leaderboard_key": "levels_completed", "name": "Levels completed", "status": "active",
                                                     "min_score": 0, "max_score": 300, "sort_order": "desc", "aggregation": "best", "reset_period": "none"})
    for i, (key, name, desc, target) in enumerate([
            ("first_plank", "First Drop", "Finish your first level", 1),
            ("tutorial_done", "Apprentice", "Finish the three tutorial levels", 3),
            ("chapter_01", "Workshop Basics", "Finish levels 1-30", 30)]):
        put_content("achievements", key, {"achievement_key": key, "name": name, "description": desc, "metric": "levels_completed",
                                          "target": target, "hidden": False, "status": "active", "sort_order": i + 1,
                                          "grants": [{"type": "currency", "code": "coins", "amount": 25}]})
    put_content("rewards", "daily_login", {"reward_key": "daily_login", "name": "Daily reward", "reward_type": "daily", "status": "active",
                                           "grants": [], "cooldown_seconds": 0, "starts_at": None, "ends_at": None,
                                           "schedule": {"reset_streak_after_missed_days": 1, "cycle": [
                                               [{"type": "currency", "code": "coins", "amount": a}] for a in (25, 25, 30, 30, 40, 40)]
                                               + [[{"type": "currency", "code": "coins", "amount": 60},
                                                   {"type": "item", "code": "booster.hint", "amount": 1}]]}})

    # 7. feature flags and client version gate
    for key, on in [("leaderboards", True), ("achievements", True), ("daily_rewards", True), ("notifications", False),
                    ("ad_rewards", False), ("challenges", False), ("liveops", False)]:
        call("PUT", "/games/%s/features/%s" % (GAME, key), {"enabled": on, "rollout_percent": 100, "platforms": [],
                                                           "min_client_version": "", "config": {}})
    for platform in ("android", "ios"):
        call("PUT", "/games/%s/versions" % GAME, {"platform": platform, "version": "0.1.0", "min_supported_version": "0.1.0",
                                                  "force_update": False, "status": "active", "release_notes": "Stage 1 test build"})

    if "--activate" in sys.argv:
        call("POST", "/games/%s/status" % GAME, {"status": "active"})

    print("\n%d call(s) failed." % len(failures) if failures else "\nAll calls succeeded.")
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main()
