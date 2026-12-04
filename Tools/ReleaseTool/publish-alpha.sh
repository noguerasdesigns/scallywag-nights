#!/bin/bash
# Publishes a standalone alpha zip as a private prerelease on the releases repo. Usage: publish-alpha.sh <project> <version> <platform>
set -u
export PATH="/opt/homebrew/bin:/usr/local/bin:$PATH"
SRC="$1"; VER="$2"; PLAT="$3"; REPO=noguerasdesigns/scallywag-nights-releases
ZIP="$SRC/Builds/Release/ScallywagNights-$VER-$PLAT.zip"; TAG="alpha-$VER-$PLAT"
echo "[$(date +%T)] publishing $ZIP as $TAG"
gh auth status 2>&1 | head -4
gh release create "$TAG" "$ZIP" --repo "$REPO" --target main --prerelease --title "Scallywag Nights $VER alpha (Windows)" --notes-file "$SRC/Builds/Release/alpha-notes.md" && echo "[$(date +%T)] DONE" || echo "[$(date +%T)] FAILED"
