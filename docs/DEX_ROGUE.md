# Dex — crewless Rogue

## Scope and assets

Dex uses the supplied `dex.glb`, retained unchanged in `models/source-upload/dex.glb`. The runtime copy in `models/chars/dex.glb` adds a 25-bone skin using the same imported-character rigging workflow as the other uploaded crews. It retains all 732,502 triangles, 378,834 weighted vertices and three 4096×4096 textures. Existing idle/walk/run/jump assets drive the rig; no new animation assets, decimation or texture reduction were introduced. Exact source/runtime SHA-256 values are in `docs/validation/dex/assets.json`.

Dex appears in the character roster, can be renamed and edited, and supports Play As without switching to a generic body. Rogue is a **role separate from combat class**. Dex's role is fixed to Rogue and his crew selector is disabled. Other characters can explicitly be assigned the role. Rogue recipes are excluded from group deployment and group assignment is rejected; applying/restoring roles is covered by tests. Existing characters retain their roles unless edited.

`roleId: rogue` and `missionMode: solo` express the requested solo-mission purpose. This change does not invent or implement missions, a mission board, rewards or story content.

## Bounded nighttime wandering

The geographic world runs at most **one Dex NPC** between 21:00 and 05:00. The existing citywide NPC/vehicle flags and the separate three-slot pedestrian pilot remain unchanged. Dex does not spawn while controlled by the player, inside buildings, after deletion, outside geographic mode, or beyond the 80 m horizontal / 8 m vertical activation range.

Two existing explicit-public-foot-access routes are registered in `config/dex-night-routes.json`:

- Downtown: `w96325601`, source segment 1; first half of the night.
- Northern bay edge: `w367833251`, source segment 5; second half.

Each is an exact 20 m source-interpolated clip. Original nodes, GPS points, tags, fractions, cells, spawn coordinates and source hashes are stored in the registry. Access uses the original explicit `foot=yes` tags; it does not borrow absent-tag access grants from the opt-in civilian pilot. Failed alternative pockets remain recorded in the actor-free physical evidence rather than being silently substituted.

Dex walks out and back with existing acceleration, braking, endpoint pauses, smooth turning and per-instance stride cadence. Routes are not connected by an invented pedestrian path. **Inter-area changes occur only offscreen**, with cleanup and fresh admission at the next pocket. This is bounded nighttime roaming, not continuous citywide navigation. At dawn a watched actor brakes and idles until offscreen before retiring.

## Safety and ownership

Every activation verifies original source hashes/nodes/tags/GPS/fractions using the existing source worker, then sweeps the entire route at no more than 0.15 m spacing. The 0.955 m buffered profile checks floor support, 16 rim samples, headroom, current mapped/infill/store obstacles and streamed surface readiness. Existing physical helper behavior, water datum and world geometry remain unchanged.

The existing motor runs at a maximum 20 Hz with interpolated presentation and movement sweeps at no more than 0.03 m. Player awareness and dynamic clearance stop Dex without moving the player. Missing geometry hides the rig and disables its passive body; recovery checks clearance before re-exposure, including a player occupying the hidden position. Source or skinned-bounds mismatch holds the route.

One pending admission reservation, generation cancellation, worker termination and final pre-exposure checks prevent duplicate actors. Cleanup removes only Dex's root/body and private cloned geometry/material/texture/skeleton resources. The cached source model and other actors' shared assets are preserved. Character refresh, deletion, controlled-character selection and page exit clean up the NPC. No NPC state is persisted; QA uses in-memory storage without forwarding browser-save writes.

## Validation and limits

`tools/characters/dex/qa.html` on the loopback-only validation server runs actor-free route sweeps and save-isolated normal gameplay. `docs/validation/dex/physical.json` records original candidate holds and successful standard/buffered routes. `gameplay.json` records rig phases, real player movement, rename/model retention, crew rejection, both full B,A,B loops, front/side/rear blocking and recovery, streaming holds, visible-transfer deferral, three teardown/recreation cycles, daytime retirement and source-hash denial.

Performance evidence is a 240-frame local observation with one genuinely active Dex, fixed QA camera and the current world/graphics. It is not a matched zero/one benchmark or acceptance of global performance budgets. Heap is a Chromium estimate and includes retained world/model resources and pending GC. Existing high-resolution model cost and geographic/performance dependencies remain open.

Protected baseline: `4e4f6d1`. Integration is narrowly journaled in `runtime-patches.json` and `creator-patches.json`; regression normalization removes only these exact reviewed edits. Original civilian pilot, police, helicopter, factions, geography, water, architecture, gameplay and character assets are otherwise preserved.

## Run and rollback

Main local play URL: `http://127.0.0.1:8007/?layout=geographic`. Dex is selectable in Characters; his NPC uses the existing world clock and the locations above. QA: run `python3 tools/characters/dex/serve.py`, then open `http://127.0.0.1:8012/tools/characters/dex/qa.html`.

Rollback the Dex implementation and its subsequent evidence-only commit with Git revert, in reverse order. Do not reset saves or revert unrelated crew work. Exact implementation/evidence commits and final regression results are recorded in the follow-up validation note.

## Recorded local result

The final gameplay evidence matches the integrated runtime SHA-256 and passes all 26 lifecycle checkpoints. The editor screenshot verifies the uploaded preview, fixed Rogue role, disabled crew selector, independently editable Shooter class and successful Save. Test storage is isolated; outer storage remained unchanged.

At 1048×720, DPR 1, one active Dex: frame p50/p95/p99 16.3/18.4/22.0 ms; render CPU p95 5.6 ms; full Dex callback CPU p95 0.9 ms. The observed frame had 313 draw calls and 1495476 triangles, with 3402 resident geometries, 293 textures and 57 programs. Heap estimate: 1.26 GB. These are observations, not causal or scalability claims.
