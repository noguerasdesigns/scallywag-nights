# Scallywag Nights: Distribution, Launcher and Auto-Update: progress

Read this first if you are resuming. Keep it current after every major task.

## Current phase
Windows and Mac editions live on GitHub Releases (2026-12-03): game 0.1.1 for both platforms, launcher 1.0.2 (test
pre-release, signed self-updates), standalone Windows alpha zip. Releases repo moved to the free **ndbuilds**
organization (playtesters get the Read role). Download page merged into ndbuilds main (Railway deploy pending check).
Next: geezy360 tests launcher 1.0.2 on his Windows PC; then promote 1.0.2 to stable (sn.sh promote-launcher 1.0.2).

## Decisions (from Bob)
- **Hosting: GitHub Releases** on the private repo `ndbuilds/scallywag-nights-releases` (release files only, never
  source). Replaces Cloudflare R2 / Railway. The R2 code path stays in the tool but is unused.
- Playtester access: the releases repo lives in the free GitHub organization **ndbuilds** (moved from the personal
  account 2026-12-03 so playtesters can have the Read role; org base permission Read). Add a playtester with
  `sn.sh collaborator <user> pull`. geezy360: read. The Unity source stays private in noguerasdesigns/scallywag-nights.
- GitHub App "Scallywag Nights Launcher" now owned by ndbuilds (same client id), installed on ndbuilds for the
  releases repo only (installation 188864528). The old installation on the personal account has no repos left. and signs in to the launcher
  with the **GitHub App "Scallywag Nights Launcher"** (client id `Iv23liZmjvX8r8jjaK9y`, app id 6049536, device flow,
  contents read + issues write + metadata read, installed only on the releases repo). No personal token, signing key or
  admin credential is ever embedded in the launcher.
- Website PR #78 (ndbuilds branch `scallywag-nights`) is optional now; still a draft, do not merge or deploy without Bob.
- Mac signing: Bob has an Apple Developer account; he enters credentials himself (`xcrun notarytool store-credentials scallywag-notary`).
- Never publish unfinished development changes without Bob's approval. Never commit from the device shell.

## Environment facts
- Unity 6000.6.9f1 (HDRP), project on ND Mobile (exFAT): `/Volumes/ND Mobile/scallywag-nights-unity`. Windows Build
  Support (Mono) installed. Single scene `Assets/ScallywagNights/Scenes/Miami2099.unity`.
- **exFAT breaks Unity's player build** (macOS "._" AppleDouble files in Library/Bee and Temp/BurstOutput). Builds run
  from a copy inside an APFS sparse image on ND Mobile: `/Volumes/ND Mobile/.sn-build.sparsebundle`, mounted at
  `/Volumes/SNBuild` (project copy at `/Volumes/SNBuild/proj`). `ReleaseAutomation.BuildWindowsApfs <version>` rsyncs
  the project in, runs Unity in batch mode (`BuildWindowsCli`), and zips to `Builds/Release/ScallywagNights-<v>-windows.zip`.
  Log: `Builds/Release/apfs.log`.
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
  release "launcher-v<v>" (latest)     installers + electron-updater feed (latest.yml, latest-mac.yml, blockmaps)
  release "alpha-<v>-<plat>"           standalone zip builds for testers without the launcher
```
- Launcher: GitHub device-flow sign-in -> reads signed channel -> downloads only missing chunks as byte ranges of packs
  through short-lived signed URLs (re-resolved when they expire) -> verifies every file's SHA-256 -> atomic switch ->
  keeps the previous version for rollback. Self-update: electron-updater private GitHub provider (latest release).
- Chunking: FastCDC (min 512 KB, avg 2 MB, max 8 MB), SHA-256, gzip. Signing: Ed25519 over canonical JSON.

## Release commands (Mac, via `ReleaseAutomation.Sn`)
- `keygen` (done), `status`, `publish-game <v> <build dir> [notes]`, `install-test`, `tag-launcher <v> <commit>`,
  `publish-launcher <v>` (downloads the CI artifacts of tag launcher-v<v> and uploads them).
- Known limit: Sn splits its argument on spaces, so notes are one word. Use the Release Manager window for real notes.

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
- Not yet tested: launcher installers on Windows hardware, GitHub sign-in with a playtester account, real update size.

## Needs Bob
1. geezy360: install launcher 1.0.2 on Windows, sign in with GitHub, install and play. Then promote 1.0.2 to stable.
2. Mac: test the 1.0.2 DMG and the game on a Mac (right-click > Open the first time; ad-hoc signed).
3. Mac notarization (optional, removes the warning): Developer ID Application certificate in the keychain and
   `xcrun notarytool store-credentials scallywag-notary`; the Release Manager then signs and notarizes Mac builds.
4. Back up `/Volumes/ND Mobile/.scallywag-release/release-key.pem` somewhere safe and private.
