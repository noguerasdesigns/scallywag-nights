#!/bin/bash
# Builds the Windows player from a copy of the project inside an APFS disk image, because Unity's build
# breaks on ND Mobile (exFAT) where macOS adds "._" files. Usage: apfs-build.sh <project> <version> <unity-binary>
set -u
SRC="$1"; VER="$2"; UNITY="$3"
IMG="/Volumes/ND Mobile/.sn-build.sparsebundle"; VOL="/Volumes/SNBuild"; DST="$VOL/proj"
OUT="$SRC/Builds/Release"; mkdir -p "$OUT"
say() { echo "[$(date +%T)] $*"; }
say "start $VER"
[ -d "$IMG" ] || hdiutil create -size 80g -type SPARSEBUNDLE -fs APFS -volname SNBuild "$IMG" || { say "FAILED create"; exit 1; }
[ -d "$VOL" ] || hdiutil attach -nobrowse "$IMG" || { say "FAILED attach"; exit 1; }
mkdir -p "$DST/Builds/Release"
say "copying project"
rsync -a --delete --exclude '._*' --exclude '.DS_Store' --exclude '/Temp' --exclude '/Logs' --exclude '/Builds' --exclude '/.git' --exclude '/Bridge' --exclude '/.sync' --exclude '/Library/Bee' "$SRC/" "$DST/" || { say "FAILED copy"; exit 1; }
find "$DST" -name '._*' -delete 2>/dev/null
say "copied; building"
SN_VERSION="$VER" "$UNITY" -batchmode -quit -nographics -projectPath "$DST" -executeMethod ScallywagNights.EditorTools.Release.ReleaseAutomation.BuildWindowsCli -logFile "$OUT/apfs-unity.log"
code=$?
cp "$DST/Builds/Release/automation.log" "$OUT/apfs-automation.log" 2>/dev/null
BD="$DST/Builds/Release/$VER/windows"
if [ $code -ne 0 ] || [ ! -f "$BD/ScallywagNights.exe" ]; then say "FAILED build exit=$code"; exit 1; fi
say "zipping"
rm -f "$OUT/ScallywagNights-$VER-windows.zip"
( cd "$BD/.." && mv windows ScallywagNights && zip -r -X -q "$OUT/ScallywagNights-$VER-windows.zip" ScallywagNights -x '*/._*' '*.DS_Store'; mv ScallywagNights windows )
ls -l "$OUT/ScallywagNights-$VER-windows.zip"; shasum -a 256 "$OUT/ScallywagNights-$VER-windows.zip"
say "DONE"
