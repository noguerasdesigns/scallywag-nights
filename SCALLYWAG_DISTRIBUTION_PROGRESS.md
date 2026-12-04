# Scallywag Nights: Distribution, Launcher and Auto-Update: progress

Read this first if you are resuming. Keep it current after every major task.

## Current phase
GitHub Releases pipeline is live and tested on real builds (2026-12-03): game 0.1.0 and Launcher 1.0.0 published, a
full install from GitHub verified on the Mac. Next: publish 0.1.1 and measure the update, a Windows hardware test of the
launcher, then the Mac game build (signing + notarization).

## Decisions (from Bob)
- **Hosting: GitHub Releases** on the private repo `noguerasdesigns/scallywag-nights-releases` (release files only, never
  source). Replaces Cloudflare R2 / Railway. The R2 code path stays in the tool but is unused.
- Playtester access: each playtester is a **read-only collaborator** on the releases repo and signs in to the launcher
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
| Update core + GitHub store/source | Done; 5 tests pass, incl. resume across expired signed URLs (fake GitHub, 0.4 s URL lifetime) |
| Release tool | Done; smoke test passes; GitHub launcher feed mapping fixed 2026-12-03 |
| Launcher CI (`.github/workflows/launcher.yml`) | Windows + Mac build on every push; tags build installers kept as artifacts (unsigned) |
| Launcher 1.0.0 | Published: https://github.com/noguerasdesigns/scallywag-nights-releases/releases/tag/launcher-v1.0.0 |
| Game 0.1.0 (Windows) | Published to the channel (1 pack, 1.52 GB of 3.16 GB) |
| Windows alpha zip 0.1.0 | https://github.com/noguerasdesigns/scallywag-nights-releases/releases/tag/alpha-0.1.0-windows |
| Mac game build, signing, notarization | Not started |

## Test results
- 2026-12-03 real install from GitHub on the Mac (no proxy), launcher install code: 0.1.0, 1.52 GB download, 3.16 GB
  installed in 337 s, 786 files verified, 0 bad.
- 2026-12-03 fake-GitHub tests: install with expired-URL recovery, incremental update about 2.5 MB of 21 MB, rollback,
  prune, read-only token cannot write.
- Not yet tested: launcher installers on Windows hardware, GitHub sign-in with a playtester account, real update size.

## Needs Bob
1. GitHub usernames of playtesters (added as read collaborators on the releases repo).
2. Windows test pass of the launcher installer.
3. Mac: Developer ID certificate + `xcrun notarytool store-credentials scallywag-notary` before the Mac release.
4. Back up `/Volumes/ND Mobile/.scallywag-release/release-key.pem` somewhere safe and private.
