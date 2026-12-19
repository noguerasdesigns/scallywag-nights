# Scallywag Nights development

The owner has chosen Three.js as the active engine, in this same GitHub repository.
Preserve the Unity branch and existing Unity work. Read docs/THREEJS_MIGRATION.md before migration work; the restored browser baseline is not full Unity feature parity.

The owner requests repository-first changes, not local-only project saves. Prefer direct GitHub changes or a remote workspace, and commit and push completed work. Do not create a new local game checkout or modify the local Unity project without authorization. Temporary runtime computation is not durable project storage. Do not claim a change is on GitHub until its remote commit is confirmed.

No public website deployment is required. Use a private Codespaces preview or a local HTTP runtime for playtesting; explain any local runtime use. Never claim GitHub source browsing itself runs the game.

Run npm test and npm run check:runtime, plus focused gameplay tests. Validate meaningful runtime changes in a real browser, record errors and evidence, and distinguish source presence from tested behavior. Preserve music, assets, geographic alignment and existing gameplay unless the requested change supersedes them.
