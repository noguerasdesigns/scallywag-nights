#!/bin/bash
# Release builds from a copy of the project inside an APFS disk image, because Unity's player build breaks on
# ND Mobile (exFAT) where macOS adds "._" files. The editor that started this stays usable.
# Usage: apfs-build.sh <project> <version> <unity binary> [platforms: windows | mac | windows,mac] [zip | nozip]
# Log lines the Release Manager reads: "RESULT <platform> OK|FAILED <build dir>", then "DONE" or "FAILED".
set -u
SRC="$1"; VER="$2"; UNITY="$3"; PLATFORMS="${4:-windows}"; ZIP="${5:-zip}"
IMG="/Volumes/ND Mobile/.sn-build.sparsebundle"; VOL="/Volumes/SNBuild"; DST="$VOL/proj"
OUT="$SRC/Builds/Release"; mkdir -p "$OUT"
say() { echo "[$(date +%T)] $*"; }
say "start $VER ($PLATFORMS)"
[ -d "$IMG" ] || hdiutil create -size 80g -type SPARSEBUNDLE -fs APFS -volname SNBuild "$IMG" || { say "FAILED create"; exit 1; }
[ -d "$VOL" ] || hdiutil attach -nobrowse "$IMG" || { say "FAILED attach"; exit 1; }
mkdir -p "$DST/Builds/Release"
say "copying project"
rsync -a --delete --exclude '._*' --exclude '.DS_Store' --exclude '/Temp' --exclude '/Logs' --exclude '/Builds' --exclude '/.git' --exclude '/Bridge' --exclude '/.sync' --exclude '/Library/Bee' "$SRC/" "$DST/" || { say "FAILED copy"; exit 1; }
find "$DST" -name '._*' -delete 2>/dev/null
say "copied; building"
SN_VERSION="$VER" SN_PLATFORMS="$PLATFORMS" "$UNITY" -batchmode -quit -projectPath "$DST" -executeMethod ScallywagNights.EditorTools.Release.ReleaseAutomation.BuildCli -logFile "$OUT/apfs-unity.log"
code=$?
cp "$DST/Builds/Release/automation.log" "$OUT/apfs-automation.log" 2>/dev/null
grep -E "mac: |BUILD " "$DST/Builds/Release/automation.log" 2>/dev/null
all=0
for P in ${PLATFORMS//,/ }; do
  BD="$DST/Builds/Release/$VER/$P"
  if [ "$P" = mac ]; then L="$BD/Scallywag Nights.app/Contents/MacOS"; else L="$BD/ScallywagNights.exe"; fi
  if [ $code -eq 0 ] && [ -e "$L" ]; then echo "RESULT $P OK $BD"; else echo "RESULT $P FAILED $BD"; all=1; fi
done
[ $all -eq 0 ] || { say "FAILED build exit=$code"; exit 1; }
if [ "$ZIP" = zip ] && [[ ",$PLATFORMS," == *,windows,* ]]; then
  say "zipping windows"
  rm -f "$OUT/ScallywagNights-$VER-windows.zip"
  ( cd "$DST/Builds/Release/$VER" && mv windows ScallywagNights && zip -r -X -q "$OUT/ScallywagNights-$VER-windows.zip" ScallywagNights -x '*/._*' '*.DS_Store'; mv ScallywagNights windows )
  ls -l "$OUT/ScallywagNights-$VER-windows.zip"; shasum -a 256 "$OUT/ScallywagNights-$VER-windows.zip"
fi
say "DONE"
