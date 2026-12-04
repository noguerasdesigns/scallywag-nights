# Scallywag Nights: Distribution, Launcher and Auto-Update: progress

Read this first if you are resuming. Keep it current after every major task.

## Current phase
Windows and Mac editions live on GitHub Releases (2026-12-03): game 0.1.1 for both platforms, launcher 1.0.2 (test
pre-release, signed self-updates), standalone Windows alpha zip. Releases repo moved to the free **ndbuilds**
organization (playtesters get the Read role). Download page live at https://nd-builds.com/scallywag-nights.
Next: geezy360 tests launcher 1.0.2 on his Windows PC. **Launcher 1.0.2 stays a test pre-release until he confirms he
can sign in, download and play the Windows game**; only then `SN promote-launcher 1.0.2` (section 10, step 7).

## Decisions (from Bob)
- **Hosting: GitHub Releases** on the private repo `ndbuilds/scallywag-nights-releases` (release files only, never
  source). Replaces Cloudflare R2 / Railway. The R2 code path stays in the tool but is unused.
- Playtester access: the releases repo lives in the free GitHub organization **ndbuilds** (moved from the personal
  account 2026-12-03 so playtesters can have the Read role; org base permission Read). Add a playtester with
  `sn.sh collaborator <user> pull`. geezy360: read. The Unity source stays private in noguerasdesigns/scallywag-nights.
- GitHub App "Scallywag Nights Launcher" now owned by ndbuilds (same client id), installed on ndbuilds for the
  releases repo only (installation 188864528). The old installation on the personal account has no repos left.
  Client id `Iv23liZmjvX8r8jjaK9y`, app id 6049536, device flow, contents read + issues write + metadata read. No
  personal token, signing key or admin credential is ever embedded in the launcher.
- Launcher self-updates are accepted only if they match `launcher/<platform>/latest.json`, signed with the release key.
- Website: static page `/scallywag-nights` in the ndbuilds app (Railway), links only; merged from PR #78 (f50b36b).
  The earlier full version (accounts, R2 APIs, admin) is kept on ndbuilds branch `scallywag-nights-full`, unused.
- Never mark a launcher stable before a real Windows player confirms sign-in, download and play.
- Mac signing: Bob has an Apple Developer account; he enters credentials himself (`xcrun notarytool store-credentials scallywag-notary`).
- Never publish unfinished development changes without Bob's approval. Never commit from the device shell.

## Environment facts
- Unity 6000.6.9f1 (HDRP), project on ND Mobile (exFAT): `/Volumes/ND Mobile/scallywag-nights-unity`. Windows Build
  Support (Mono) installed. Single scene `Assets/ScallywagNights/Scenes/Miami2099.unity`.
- **exFAT breaks Unity's player build** (macOS "._" AppleDouble files in Library/Bee and Temp/BurstOutput). Builds run
  from a copy inside an APFS sparse image on ND Mobile: `/Volumes/ND Mobile/.sn-build.sparsebundle`, mounted at
  `/Volumes/SNBuild` (project copy at `/Volumes/SNBuild/proj`). The Release Manager's Build and Test (or
  `ReleaseAutomation.BuildApfs <version> <windows,mac> <zip>`) rsyncs the project in, runs Unity in batch mode
  (`ReleaseAutomation.BuildCli`) and leaves builds in `/Volumes/SNBuild/proj/Builds/Release/<v>/<platform>`.
  Log: `Builds/Release/apfs.log` (+ `apfs-unity.log`).
- Git: game repo `noguerasdesigns/scallywag-nights`. Game work on `arena`; distribution work on **`distribution`**.
  Backup branch `backup/pre-distribution-2026-12-03`.
- This cloud session cannot create GitHub releases or push tags. Release steps that need that run on the Mac with the
  gh CLI's own sign-in via `ReleaseAutomation.Sn "<command>"` -> `Tools/ReleaseTool/sn.sh` (log `Builds/Release/sn-<command>.log`).
- Release settings folder (Mac only): `/Volumes/ND Mobile/.scallywag-release` (`release-key.pem` private signing key:
  **back it up**; `release-key.pub.pem`; `staging/`). Key id `2680d59e1c2fcae1`; public key committed at
  `Distribution/launcher/release-key.pub.pem`.

## Architecture (GitHub)
```
releases repo (private)
  release "channels" (prerelease)      latest-<plat>.json, archive-<plat>-<v>.json, history.json, news.json (all signed)
  release "game-<v>" (prerelease)      manifest-<plat>.json (signed) + pack-<plat>-<n>.bin (gzip'd chunks, <= 1.5 GiB each)
  release "launcher-v<v>"              installers + electron-updater feed; a pre-release until promoted to "latest"
  channels: launcher-<plat>.json       signed launcher record (SHA-512 of every launcher file) for self-update checks
  release "alpha-<v>-<plat>"           standalone zip builds for testers without the launcher
```
- Launcher: GitHub device-flow sign-in -> reads signed channel -> downloads only missing chunks as byte ranges of packs
  through short-lived signed URLs (re-resolved when they expire) -> verifies every file's SHA-256 -> atomic switch ->
  keeps the previous version for rollback. Self-update: electron-updater private GitHub provider (latest release),
  installed only after the downloaded file matches the signed launcher record.
- Chunking: FastCDC (min 512 KB, avg 2 MB, max 8 MB), SHA-256, gzip. Signing: Ed25519 over canonical JSON.

## Operations manual

Everything below runs on the Mac with ND Mobile plugged in. The game and launcher files live only on GitHub Releases
(`ndbuilds/scallywag-nights-releases`); the website only links there, so no game or update download ever goes through
Railway. Keep it that way: never upload a build, zip or installer to the website or any other server.

Terminal shortcuts used below (run from the project folder):
```
cd "/Volumes/ND Mobile/scallywag-nights-unity"
SN() { bash Tools/ReleaseTool/sn.sh "$PWD" "$@"; }          # release script (uses the GitHub CLI's own sign-in)
RT() { node Tools/ReleaseTool/release-tool.cjs "$@"; }       # release tool (reads github.env in the settings folder)
```

### 1. Before every release (2 minutes)
1. ND Mobile is plugged in and Unity is open on the project.
2. `gh auth status` says you are signed in as noguerasdesigns. If not: `gh auth login` (you type your own credentials).
3. `SN key-check` prints `"keyId":"2680d59e1c2fcae1"` and `matches the key compiled into the launcher`.
   If it says the key is missing, restore it (section 6) before doing anything else.
4. Optional: `SN list-releases` shows what is on GitHub.

### 2. Publish a Windows and/or Mac game update with the Release Manager
1. Unity: **Scallywag > Release Manager**. Press **Refresh**: the summary at the top shows the live Windows and macOS versions
   and `github:ndbuilds/scallywag-nights-releases`.
2. **Version**: already filled with the next patch number (e.g. 0.1.2). It must be higher than the live version.
3. **Title** (short) and **Release notes** (shown in the launcher).
4. Tick **Windows x64** and/or **macOS (Apple silicon + Intel)**. Tick "Also make the standalone Windows zip" only if
   you also want a new zip for testers without the launcher (section 9).
5. **Build and Test**. The build runs in the background in a copy of the project on the SNBuild disk image (ND Mobile's
   exFAT format breaks Unity's own player build), so Unity stays usable. Expect 15 to 40 minutes. Progress shows in the
   window and in `Builds/Release/apfs.log`. Mac builds are signed automatically (ad-hoc until a Developer ID is set up).
   Nothing is uploaded at this stage.
6. When it says **"Tested. Review the sizes, then Publish Update."**, check each platform's line: files changed and how
   much players will download (a small fix should be MB, not GB).
7. **Publish Update** and confirm. New data is uploaded first; the launchers' "live" pointer moves last, so players
   never see a half-uploaded release. The log ends with "All platforms published".
8. Check it (section 3).

Do not close Unity, recompile scripts or quit between Build and Test and Publish: the window forgets the tested build
(the staged files stay on ND Mobile; see section 5 if that happens).

### 3. Check an update after publishing
- Release Manager **Refresh**: the new version is live for each platform you published.
- `SN install-test windows` (or `mac`): installs/updates a test copy on the SNBuild image from GitHub with the launcher's
  own code and verifies every file (`verify bad 0`).
- On a PC with the launcher: **Release notes > Check for updates**. Launchers also check on start and every 30 minutes.

### 4. Roll back a bad game update
- **Release Manager > Roll back Windows** (or **Roll back macOS**). The live release is marked "withdrawn" and every
  launcher goes back to the previous release on its next check, downloading only the parts that differ. Saves are not
  touched. Terminal equivalent: `RT rollback --platform windows`.
- To a specific older version: `RT rollback --platform windows --to 0.1.0` (any version that was not withdrawn and is
  still on GitHub).
- To fix forward instead: publish a new, higher version with the fix (section 2). A withdrawn version number cannot be
  reused.
- A single player can also go back on their own PC: launcher **Settings > Go back to the previous version** (turns off
  automatic updates for them until they update again).
- Housekeeping (only when nothing needs rolling back): `RT prune --dry-run` lists old game releases that are no longer
  needed (it always keeps the live and previous release per platform); run `RT prune` to delete them.

### 5. Recover from a failed publication
| What happened | Effect on players | What to do |
|---|---|---|
| Build and Test failed | none, nothing uploaded | Read the Release Manager log and `Builds/Release/apfs-unity.log` (compile errors appear there). Fix, then Build and Test again. If the SNBuild disk is missing: `hdiutil attach "/Volumes/ND Mobile/.sn-build.sparsebundle"` |
| "Prepare failed" | none | Usually GitHub sign-in (`gh auth status`) or the key (`SN key-check`). Fix and press Build and Test again |
| "already the published version" | none | Choose a higher version number |
| Publish failed part-way (network, Mac asleep) | none: the live pointer only moves at the very end | Press **Publish Update** again. It re-uploads what is missing and replaces any half-uploaded file |
| Unity was restarted before publishing finished | none | The build is still staged on ND Mobile. In Terminal: `RT publish --platform windows --version 0.1.2 --notes-file "/Volumes/ND Mobile/.scallywag-release/staging/notes-0.1.2.txt"` (repeat with `--platform mac`). Or simply Build and Test again |
| Published, but the game is broken | players get it on their next check | Roll back (section 4), then fix forward |
| Not sure what is live | | Release Manager Refresh, `SN list-releases`, `RT status` |

GitHub keeps every release asset until you delete it, and every published version stays installable until pruned.

### 6. Back up the release signing key
The key is two files in `/Volumes/ND Mobile/.scallywag-release/`:
- `release-key.pem`: the PRIVATE key (key id 2680d59e1c2fcae1). It signs every game release and launcher update.
  Whoever has it can publish updates every launcher trusts. Never put it in git, chat, email or cloud storage
  unencrypted, and never on the website.
- `release-key.pub.pem`: the public key (also committed at `Distribution/launcher/release-key.pub.pem`).

Make an encrypted backup (you choose the password and keep it in your password manager):
```
hdiutil create -size 20m -fs APFS -encryption AES-256 -volname "SN Release Key" ~/Desktop/sn-release-key-backup.dmg
hdiutil attach ~/Desktop/sn-release-key-backup.dmg
cp "/Volumes/ND Mobile/.scallywag-release/release-key.pem" "/Volumes/ND Mobile/.scallywag-release/release-key.pub.pem" "/Volumes/SN Release Key/"
diff "/Volumes/ND Mobile/.scallywag-release/release-key.pem" "/Volumes/SN Release Key/release-key.pem" && echo "backup OK"
hdiutil detach "/Volumes/SN Release Key"
```
Keep two copies of `sn-release-key-backup.dmg` in different places (for example a USB stick in a drawer and your
iCloud Drive; the file is encrypted). Check once in a while that it still opens.

### 7. Restore the release signing key (new Mac, wiped or replaced ND Mobile)
```
hdiutil attach /path/to/sn-release-key-backup.dmg            # asks for the backup password
mkdir -p "/Volumes/ND Mobile/.scallywag-release"
cp "/Volumes/SN Release Key/release-key.pem" "/Volumes/SN Release Key/release-key.pub.pem" "/Volumes/ND Mobile/.scallywag-release/"
chmod 600 "/Volumes/ND Mobile/.scallywag-release/release-key.pem"
hdiutil detach "/Volumes/SN Release Key"
SN set-repo                                                   # recreates github.env for ndbuilds/scallywag-nights-releases
SN key-check                                                  # must print 2680d59e1c2fcae1 and "matches"
```
Then `gh auth login` if this Mac is new, and Refresh in the Release Manager.
The release tool refuses to create a new key while the old public key is still in the folder, so pressing
"Set up release key" with a missing private key can no longer replace it by accident: restore the backup instead.

### 8. If the private key is truly lost (no backup)
Installed launchers only trust key 2680d59e1c2fcae1, so they will reject every release signed with a new key and will
not update themselves. Recovery:
1. `RT keygen --new` (the old public key is kept as `release-key.pub.pem.replaced-<time>`), then Release Manager
   **Set up release key** to write the new public key into `Distribution/launcher/release-key.pub.pem`. Commit it.
2. Build a new launcher version with the new key (section 10, steps 1 to 6) and give every playtester the new
   installer link: they must install it by hand.
3. Publish the game again as a new version for each platform (section 2) so it is signed with the new key.
This is why the backup in section 6 matters.

### 9. Standalone Windows zip (testers without the launcher)
Tick "Also make the standalone Windows zip" in Build and Test. The zip lands in `Builds/Release/` and can be published
as its own pre-release with `bash Tools/ReleaseTool/publish-alpha.sh "$PWD" <version> windows` (edit
`Builds/Release/alpha-notes.md` first). The existing `alpha-0.1.0-windows` release stays as it is.

### 10. Publish a new launcher version
1. Change the launcher on the `distribution` branch and raise `Distribution/launcher/package.json` "version".
2. Push. Wait until both GitHub Actions workflows on that commit are green: **Launcher** (Windows and Mac installers)
   and **Launcher Windows test** (unit tests, real install, GitHub sign-in screen, browser opening, uninstall, full
   install/play/update/repair test).
3. `SN tag-launcher <version> <full 40-character commit id>`: starts the installer build for the tag.
4. When the tagged **Launcher** run is green: `SN publish-launcher <version>`. It uploads the installers, the update
   files and the **signed launcher record**, and leaves the release as a labeled **test pre-release** (installed
   launchers do not update to pre-releases).
5. `SN verify-launcher <version>`: must print `LAUNCHER RECORDS OK` (the genuine files verify; tampered ones are rejected).
6. Give testers the direct link
   `https://github.com/ndbuilds/scallywag-nights-releases/releases/download/launcher-v<version>/Scallywag-Nights-Launcher-<version>-windows.exe`
   (Mac: `...-mac.dmg`).
7. Only after a real Windows player (geezy360) confirms sign-in, game download and play (and a Mac check for Mac
   changes): `SN promote-launcher <version>`. It becomes the stable release and installed launchers update to it,
   after checking its SHA-512 against the record signed with the release key.
8. Website: set `SN_LAUNCHER_VERSION` (and `SN_LAUNCHER_IS_TEST`) in `lib/scallywag-downloads.ts` in the ndbuilds repo,
   build, merge. The page only links to GitHub.

### 11. Playtesters
- Add: they send their GitHub username, then `SN collaborator <username> pull` (read-only: download and update, never
  change or delete releases). They accept the email invitation.
- Remove: GitHub > ndbuilds/scallywag-nights-releases > Settings > Collaborators and teams > Remove.
- They sign in to the launcher with GitHub (device code); the "Scallywag Nights Launcher" GitHub App can only read
  this one repository and open bug-report issues in it.

### 12. Command reference
| Command | What it does |
|---|---|
| `SN key-check` | signing key present and matching the launchers |
| `SN set-repo` | point the release settings at ndbuilds/scallywag-nights-releases |
| `SN status` / `RT status` | live versions, history, storage |
| `SN list-releases` | every release file on GitHub (audit) |
| `SN install-test <windows\|mac>` | install/update a test copy from GitHub and verify every file |
| `RT rollback --platform <p> [--to <v>]` | emergency game rollback |
| `RT prune --dry-run` | which old game releases could be deleted |
| `SN collaborator <user> pull` | add or change a playtester to read-only |
| `SN tag-launcher <v> <commit>` / `SN publish-launcher <v>` / `SN verify-launcher <v>` / `SN promote-launcher <v>` | launcher releases |
| `SN label-launcher <v>` | (re)label a launcher release and make it a test pre-release again (demote) |


## Status
| Component | Status |
|---|---|
| Update core + GitHub store/source | Done; tests pass on Linux and on a Windows runner; follows repo-move redirects |
| Release tool | Done; smoke test passes, incl. signed launcher records |
| Launcher CI (`launcher.yml`) | Windows NSIS + Mac universal DMG/ZIP on every push; Mac app ad-hoc signed (no Developer ID yet) |
| Launcher Windows test (`launcher-windows-test.yml`) | Real Windows runner: unit tests (update verification), installer, install, shortcuts, launch, real GitHub sign-in code, browser opening, uninstall, full e2e. Passing on 513dafc |
| Launcher 1.0.0 / 1.0.1 | Test pre-releases, superseded. They address the repo by its old owner and cannot download after the move: reinstall 1.0.2 |
| Launcher 1.0.2 | Test pre-release: https://github.com/ndbuilds/scallywag-nights-releases/releases/download/launcher-v1.0.2/Scallywag-Nights-Launcher-1.0.2-windows.exe (Mac: ...-mac.dmg). Self-updates verified against signed records (tested on the published files: genuine accepted, tampered and wrong-version rejected) |
| Game Windows 0.1.1 | Live; full 1.52 GB, update from 0.1.0 = 176 KB; install + update verified from GitHub on the Mac |
| Game Mac 0.1.1 | Live; built and published through the Release Manager; 63.8 MB new upload (shares chunks with Windows); full 1.53 GB; install verified (787 files, 0 bad) |
| Windows alpha zip 0.1.0 | https://github.com/ndbuilds/scallywag-nights-releases/releases/tag/alpha-0.1.0-windows (keep) |
| Release Manager | Verified: Refresh, Build and Test (APFS image, Mac), Publish (mac 0.1.1). Scriptable with ReleaseManager.Run |
| Website | ndbuilds PR #78 merged (f50b36b): static /scallywag-nights page, all links to GitHub assets, no Railway bandwidth |

## Test results
- 2026-12-03 real install from GitHub on the Mac (no proxy), launcher install code: 0.1.0, 1.52 GB download, 3.16 GB
  installed in 337 s, 786 files verified, 0 bad.
- 2026-12-03 fake-GitHub tests: install with expired-URL recovery, incremental update about 2.5 MB of 21 MB, rollback,
  prune, read-only token cannot write.
- 2026-12-03 update 0.1.0 to 0.1.1 from GitHub: 176 KB download, 786 files verified, 0 bad.
- 2026-12-03 Mac 0.1.1 from GitHub: 1.53 GB download, 3.20 GB installed in 395 s, 787 files verified, 0 bad.
- 2026-12-03 Windows runner (real Windows): installer, shortcuts, launch, GitHub device code, "Copy code and open
  GitHub" opens Edge (not Outlook), uninstall, launcher e2e (install, play, update, repair), 7 update-verification tests.
- 2026-12-03 published launcher 1.0.2 records: genuine Windows installer and Mac zip accepted, tampered copies and a
  wrong version rejected. Old-owner address (noguerasdesigns) works through GitHub's redirect with 1.0.2+ code.
- Not yet tested (needs geezy360's PC or a Mac): sign-in with a real playtester account, the real game download through
  the launcher, the Unity game running on real hardware, the Mac launcher DMG.

## Needs Bob
1. geezy360: install launcher 1.0.2 on Windows, sign in with GitHub, install and play. Then promote 1.0.2 to stable.
2. Mac: test the 1.0.2 DMG and the game on a Mac (right-click > Open the first time; ad-hoc signed).
3. Mac notarization (optional, removes the warning): Developer ID Application certificate in the keychain and
   `xcrun notarytool store-credentials scallywag-notary`; the Release Manager then signs and notarizes Mac builds.
4. Back up `/Volumes/ND Mobile/.scallywag-release/release-key.pem` somewhere safe and private.
