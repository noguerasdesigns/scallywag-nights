#!/bin/bash
# Release jobs the Release Manager / ReleaseAutomation.Sn runs in the background on this Mac, using the gh CLI's own
# sign-in (never a token stored in the project). Usage: sn.sh <project> <command> [args]
#   keygen                                    create the signing key once; copies the PUBLIC key to Builds/Release
#   status                                    published game releases
#   publish-game <version> <build dir> [notes]   prepare + publish a Windows game release to the launcher channel
#   install-test                                 install/update the live Windows release with the launcher's own code
#                                                (into the APFS build image, no proxy: like a player's PC)
#   tag-launcher <version> <commit>              tag launcher-v<version> on the game repo, which starts the installer CI
#   publish-launcher <version>                   download the CI installers for tag launcher-v<version> and publish them
set -u
export PATH="/opt/homebrew/bin:/usr/local/bin:$PATH"
SRC="$1"; CMD="$2"; shift 2
REPO=noguerasdesigns/scallywag-nights-releases; GAME_REPO=$(cd "$SRC" && git remote get-url origin 2>/dev/null | sed -E 's#.*github.com[:/]##; s#\.git$##')
HOMEDIR="/Volumes/ND Mobile/.scallywag-release"
TOOL=(node "$SRC/Tools/ReleaseTool/release-tool.cjs")
say() { echo "[$(date +%T)] $*"; }
fail() { say "FAILED $*"; exit 1; }
say "sn $CMD $*"
case "$CMD" in
  keygen)
    "${TOOL[@]}" keygen || fail keygen
    cp "$HOMEDIR/release-key.pub.pem" "$SRC/Builds/Release/release-key.pub.pem" || fail copy ;;
  status) "${TOOL[@]}" status --github "$REPO" || fail status ;;
  publish-game)
    VER="$1"; BUILD="$2"; NOTES="${3:-}"
    "${TOOL[@]}" prepare --github "$REPO" --platform windows --version "$VER" --build "$BUILD" --launch ScallywagNights.exe --title "Scallywag Nights" || fail prepare
    if [ -n "$NOTES" ]; then "${TOOL[@]}" publish --github "$REPO" --platform windows --version "$VER" --notes "$NOTES" || fail publish
    else "${TOOL[@]}" publish --github "$REPO" --platform windows --version "$VER" || fail publish; fi ;;
  install-test)
    T=$(gh auth token) node "$SRC/Tools/ReleaseTool/install-test.cjs" /Volumes/SNBuild/install-test || fail install-test ;;
  tag-launcher)
    gh api "repos/$GAME_REPO/git/refs" -f ref="refs/tags/launcher-v$1" -f sha="$2" --jq .ref || fail "tag launcher-v$1" ;;
  publish-launcher)
    VER="$1"; W="$SRC/Builds/Release/launcher-$VER"; rm -rf "$W"; mkdir -p "$W"
    RUN=$(gh run list -R "$GAME_REPO" --workflow launcher.yml --branch "launcher-v$VER" --status success --limit 1 --json databaseId --jq '.[0].databaseId')
    [ -n "$RUN" ] || fail "no successful launcher build for launcher-v$VER in $GAME_REPO"
    say "downloading run $RUN"
    gh run download "$RUN" -R "$GAME_REPO" -D "$W" || fail download
    find "$W" -name '._*' -delete 2>/dev/null
    EXE=$(ls "$W"/launcher-windows/*.exe | grep -iv uninstall | head -1); DMG=$(ls "$W"/launcher-mac/*.dmg | head -1)
    "${TOOL[@]}" launcher --github "$REPO" --platform windows --version "$VER" --file "$EXE" --feed-dir "$W/launcher-windows" || fail "launcher windows"
    "${TOOL[@]}" launcher --github "$REPO" --platform mac --version "$VER" --file "$DMG" --feed-dir "$W/launcher-mac" || fail "launcher mac"
    gh release edit "launcher-v$VER" -R "$REPO" --title "Scallywag Nights Launcher $VER" --latest || true ;;
  *) fail "unknown command $CMD" ;;
esac
say DONE
