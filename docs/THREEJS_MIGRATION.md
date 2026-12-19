# Unity → Three.js migration

## Owner decision

Move active development to Three.js **inside noguerasdesigns/scallywag-nights**, preserve Unity, and store future completed changes in GitHub rather than only on the local machine. Provide a working preview. No public website deployment is requested.

## Source checkpoints

- Browser foundation: main at `cc19a7da84cbcaf6dd5158da8035ed54dc898352`.
- Published Unity source: unity at `54f69d6552e29f3d310b62a5a7a67d9be2a62984`.
- Latest local Unity text-source snapshot: `migration/unity-source/`, with an inventory in `migration/unity-source-manifest.json`. This preserves 235 source/configuration/reference files, including newer Office, Arena, SecureSites and Underwater code. Binary assets, scenes, metadata and files outside the selected source roots have not been archived. Do not delete the local Unity project or claim a full asset transfer.

## Available in the browser foundation

Existing Three.js world, geographic layout, GLB cast and creator assets, movement, vehicles, shops, police, UI and playtest hooks are retained. Presence in the source is not proof of full gameplay validation or parity.

## Added for repository-first development

- Node game server without npm dependencies; GLB MIME types, HEAD and byte ranges.
- Private Codespaces preview configuration and launch instructions.
- Automated server and browser-script syntax checks in GitHub Actions.
- Historical Unity branch retained as migration reference.

## Still to transfer and validate

These are migration work items, not completed features:

- Text-source snapshot preserved (235 files). Complete binary-asset, scene, metadata and data inventory before claiming a full transfer.
- Current Skydeck VIP office, duplicate top-floor megayacht office, yacht fleet and their interactions.
- Full regional Greater Miami and coastal infrastructure additions.
- Miami real-time clock and seasonal solar lighting.
- Mothership solid hull, skydeck entrance, Mirror City, abductions and capsule hallways.
- Underwater South Beach, SeaDwellers and activity.
- Current character powers, factions, NPC schedules and population.
- Latest menus, creator, navigation, traffic and camera behavior.
- Current private transit, residential interiors and other Unity-only systems.
- Full end-to-end gameplay, rendering performance and asset licensing verification.

## Next concrete step

Run and visually verify the preserved Three.js game, then inventory the latest Unity source and assets against its browser counterparts. Port systems in reviewable changes with tests and migration evidence. Do not represent this browser foundation as a completed Unity conversion.

## Verification of the first browser checkpoint

GitHub Actions run 50469471166 passed: server integration tests, parsing all classic inline game scripts, existing idle-pose regression and city-loading queue regression. In the real browser, Explore entered the geographic world; the Skydeck, pool, characters and HUD rendered; W moved the player; Menu paused the game; Character Creator opened its roster and controls, then closed back to play. The first cold asset load showed water temporarily before the world loaded. One existing Three.js RGB-render-target warning was observed. No full-city, vehicle, combat or Unity parity acceptance follows from these checks.

## Cold-start correction

Explore now waits for core city assets before resetting/spawning the player. Existing geographic streaming continues after play begins; awaiting the entire geographic build from the menu was removed after a real-browser loading stall. Duplicate starts are suppressed and a failed load leaves a retryable menu instead of dropping the player into an unloaded world. Focused tests cover deferred core-asset readiness, duplicate clicks, timeout and retry.
