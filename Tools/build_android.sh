#!/usr/bin/env bash
# Screw Club - headless Android build on Linux/macOS (no Unity window).
#   UNITY=/path/to/Unity Tools/build_android.sh [--emulator] [--development] [output.apk|output.aab]
# --emulator adds x86_64 so the APK also runs on the Android emulator.
# Signing: export SC_KEYSTORE, SC_KEYSTORE_PASS, SC_KEY_ALIAS, SC_KEY_PASS for a release key;
# otherwise Unity's debug key is used (fine for testing only).
set -euo pipefail
cd "$(dirname "$0")/.."
UNITY="${UNITY:-$HOME/Unity/Hub/Editor/6000.3.31f1/Editor/Unity}"
PROJECT="$PWD/ScrewClub"
LOGS="$PWD/Builds/logs"; mkdir -p "$LOGS"
EMU=""; OUT="$PWD/Builds/Android/ScrewClub.apk"
DEV=""
for a in "$@"; do case "$a" in --emulator) EMU="-emulator";; --development) DEV="-development";; /*) OUT="$a";; *) OUT="$PWD/$a";; esac; done

run() { # name, extra args...
  local name="$1"; shift
  echo ">> $name (log: $LOGS/$name.log)"
  "$UNITY" -batchmode -nographics -buildTarget Android -projectPath "$PROJECT" -logFile "$LOGS/$name.log" "$@" \
    || { echo "!! $name failed, see $LOGS/$name.log"; grep -E "error CS|Exception|BuildFailed|Error building" "$LOGS/$name.log" | head -20; exit 1; }
}

# 1. TextMeshPro essentials: Unity must import them before the font can be made.
if [ ! -f "$PROJECT/Assets/TextMesh Pro/Resources/TMP Settings.asset" ]; then
  [ -d "$PROJECT/Library/PackageCache" ] || run import -quit            # first open: resolves packages
  PKG=$(find "$PROJECT/Library/PackageCache" -name "TMP Essential Resources.unitypackage" | head -1)
  run tmp -quit -importPackage "$PKG"
fi
# 2. Set Up Project (scene, prefab, font, URP, player settings)
run setup -quit -executeMethod ScrewClub.EditorTools.CIBuild.Setup
grep -E "^• " "$LOGS/setup.log" | sort -u
# 3. Build
run build -executeMethod ScrewClub.EditorTools.CIBuild.BuildAndroid -out "$OUT" $EMU $DEV
grep "Screw Club build:" "$LOGS/build.log"
ls -lh "$OUT"
