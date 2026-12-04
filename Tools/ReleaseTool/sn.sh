#!/bin/bash
# Release jobs the Release Manager / ReleaseAutomation.Sn runs in the background on this Mac, using the gh CLI's own
# sign-in (never a token stored in the project). Usage: sn.sh <project> <command> [args]
#   keygen                                    create the signing key once; copies the PUBLIC key to Builds/Release
#   status                                    published game releases
#   key-check                                 the signing key is present and its id matches the launchers (2680d59e1c2fcae1)
#   publish-game <version> <build dir> [notes]   prepare + publish a Windows game release to the launcher channel
#   install-test                                 install/update the live Windows release with the launcher's own code
#                                                (into the APFS build image, no proxy: like a player's PC)
#   label-launcher <version>                     clear labels on a launcher release, drop optional blockmaps, mark it a
#                                                test pre-release (use promote-launcher once it is verified on Windows)
#   promote-launcher <version>                   mark a verified launcher release as the stable latest release
#   set-repo                                     point the release settings (github.env) at the distribution repo
#   verify-launcher <version>                    check the published launcher update records (genuine accepted, tampered rejected)
#   list-releases                                every release asset (tag, prerelease, name, size, id), for audits
#   collaborator <user> <pull|push>              set a playtester's access to the releases repo (pull = read-only)
#   tag-launcher <version> <commit>              tag launcher-v<version> on the game repo, which starts the installer CI
#   publish-launcher <version>                   download the CI installers for tag launcher-v<version> and publish them
set -u
export PATH="/opt/homebrew/bin:/usr/local/bin:$PATH"
SRC="$1"; CMD="$2"; shift 2
REPO=ndbuilds/scallywag-nights-releases; GAME_REPO=$(cd "$SRC" && git remote get-url origin 2>/dev/null | sed -E 's#.*github.com[:/]##; s#\.git$##')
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
  key-check)
    "${TOOL[@]}" keygen | grep -o '"keyId":"[0-9a-f]*"' || fail "no signing key (restore release-key.pem from the backup)"
    grep -q "$(sed -n 2p "$HOMEDIR/release-key.pub.pem")" "$SRC/Distribution/launcher/release-key.pub.pem" && echo "matches the key compiled into the launcher" || fail "the key does not match Distribution/launcher/release-key.pub.pem" ;;
  publish-game)
    VER="$1"; BUILD="$2"; NOTES="${3:-}"
    "${TOOL[@]}" prepare --github "$REPO" --platform windows --version "$VER" --build "$BUILD" --launch ScallywagNights.exe --title "Scallywag Nights" || fail prepare
    if [ -n "$NOTES" ]; then "${TOOL[@]}" publish --github "$REPO" --platform windows --version "$VER" --notes "$NOTES" || fail publish
    else "${TOOL[@]}" publish --github "$REPO" --platform windows --version "$VER" || fail publish; fi ;;
  install-test)
    # optional: install-test <platform> <owner> <probe>  (owner noguerasdesigns = how launchers before 1.0.2 address the repo)
    T=$(gh auth token) SN_PLATFORM="${1:-windows}" SN_OWNER="${2:-ndbuilds}" SN_MODE="${3:-}" node "$SRC/Tools/ReleaseTool/install-test.cjs" "/Volumes/SNBuild/install-test${1:+-$1}" || fail install-test ;;
  label-launcher|promote-launcher)
    VER="$1"; TAG="launcher-v$VER"
    if [ "$CMD" = promote-launcher ]; then
      gh release edit "$TAG" -R "$REPO" --prerelease=false --latest --title "Scallywag Nights Launcher $VER" || fail promote
    else
      gh release edit "$TAG" -R "$REPO" --prerelease --latest=false --title "Scallywag Nights Launcher $VER (test build, not yet verified on Windows)" --notes-file <(sed "s/{{VER}}/$VER/g" "$SRC/Tools/ReleaseTool/launcher-notes.md") || fail edit
      for a in $(gh release view "$TAG" -R "$REPO" --json assets --jq '.assets[].name' | grep '\.blockmap$'); do gh release delete-asset "$TAG" "$a" -R "$REPO" -y || fail "delete $a"; done
      gh api "repos/$REPO/releases/tags/$TAG" --jq '.assets[] | "\(.id) \(.name)"' | while read -r ID NAME; do
        case "$NAME" in
          *-windows.exe) L="WINDOWS INSTALLER - $NAME" ;;
          *-mac.dmg) L="MAC INSTALLER - $NAME" ;;
          *) L="update data, do not download - $NAME" ;;
        esac
        gh api -X PATCH "repos/$REPO/releases/assets/$ID" -f label="$L" --jq .label || fail "label $NAME"
      done
    fi ;;
  set-repo)
    mkdir -p "$HOMEDIR"
    if [ -f "$HOMEDIR/github.env" ] && grep -q '^GITHUB_REPO=' "$HOMEDIR/github.env"; then
      sed -i '' "s#^GITHUB_REPO=.*#GITHUB_REPO=$REPO#" "$HOMEDIR/github.env" || fail set-repo
    else echo "GITHUB_REPO=$REPO" >> "$HOMEDIR/github.env" || fail set-repo; fi
    grep '^GITHUB_REPO=' "$HOMEDIR/github.env" ;;
  verify-launcher)
    T=$(gh auth token) node "$SRC/Tools/ReleaseTool/verify-launcher.cjs" "$1" || fail verify-launcher ;;
  list-releases)
    gh api "repos/$REPO/releases?per_page=100" --paginate --jq '.[] | .tag_name as $t | .prerelease as $p | .assets[] | [$t, $p, .name, .size, .id] | @tsv' | sort || fail list
    gh api "repos/$REPO" --jq '"repo: \(.full_name) private=\(.private) size=\(.size)KB"' || fail repo ;;
  collaborator)
    gh api -X PUT "repos/$REPO/collaborators/$1" -f permission="$2" --silent || fail "set $1 to $2"
    gh api "repos/$REPO/collaborators/$1/permission" --jq '"\(.user.login): \(.permission) (role \(.role_name))"' || fail "read $1" ;;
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
    # stays a labeled test pre-release: installed launchers only update to it after promote-launcher
    bash "$0" "$SRC" label-launcher "$VER" || fail "label launcher-v$VER" ;;
  *) fail "unknown command $CMD" ;;
esac
say DONE
