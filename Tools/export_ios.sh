#!/usr/bin/env bash
# Screw Club - headless iOS export on Linux/macOS/Windows (Git Bash): writes the Xcode project, no Unity window.
#   UNITY=/path/to/Unity Tools/export_ios.sh [--development] [output_folder]
# Needs Unity's iOS Build Support module. Building, signing and TestFlight then happen in Xcode on a Mac:
# open <output_folder>/Unity-iPhone.xcodeproj, pick the team under Signing & Capabilities, and Archive.
# The Sign in with Apple capability is added automatically (Assets/ScrewClub/Editor/IosPostBuild.cs).
# The first export re-imports the pictures for iOS (a few minutes); the next Android build switches back.
set -euo pipefail
cd "$(dirname "$0")/.."
UNITY="${UNITY:-$HOME/Unity/Hub/Editor/6000.3.29f1/Editor/Unity}"
PROJECT="$PWD/ScrewClub"
LOGS="$PWD/Builds/logs"; mkdir -p "$LOGS"
OUT="$PWD/Builds/iOS/ScrewClub_Xcode"
DEV=""
for a in "$@"; do case "$a" in --development) DEV="-development";; /*) OUT="$a";; *) OUT="$PWD/$a";; esac; done

echo ">> ios export (log: $LOGS/ios_export.log)"
"$UNITY" -batchmode -nographics -buildTarget iOS -projectPath "$PROJECT" -logFile "$LOGS/ios_export.log" \
  -executeMethod ScrewClub.EditorTools.CIBuild.BuildIOS -out "$OUT" $DEV \
  || { echo "!! iOS export failed, see $LOGS/ios_export.log"; grep -E "error CS|Exception|BuildFailed|Error building" "$LOGS/ios_export.log" | head -20; exit 1; }
grep -E "Screw Club iOS" "$LOGS/ios_export.log"
ls -d "$OUT/Unity-iPhone.xcodeproj"
