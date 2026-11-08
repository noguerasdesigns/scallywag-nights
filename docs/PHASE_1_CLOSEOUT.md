# Phase 1 Conditional Closeout — Geography and World Foundation

Date: November 8, 2026. Status: **FOUNDATION COMPLETE — CONDITIONAL**. Official authority: [ROADMAP.md](ROADMAP.md). Technical evidence: [Phase 1A](PHASE_1A_REPORT.md), [Phase 1B](PHASE_1B_REPORT.md), [Phase 1C](PHASE_1C_REPORT.md), [Phase 1D](PHASE_1D_REPORT.md) and [DEVELOPMENT_AUDIT.md](DEVELOPMENT_AUDIT.md).

Phase 1A–1D are complete as scoped foundation/validation/targeted-streaming work. This conditional closeout permits a gated planning handoff; it does **not** declare all geography/navigation or performance issues resolved, certify a release, approve route permissions, accept proposed budgets or authorize live gameplay activation. Earlier reports remain historical technical evidence. Their administrative statements holding Phase 1 closure are superseded only by this conditional status; their unresolved findings are preserved in [OPEN_DEPENDENCIES.md](OPEN_DEPENDENCIES.md).

## Final protected development baseline

**Runtime/data/asset baseline: `4dc3b90f75b0ffa60b7d71e9ef15e84fb598c8ec` (`4dc3b90`).** It includes the Phase 1D implementation (`eafc584`), matched evidence and ownership report. The subsequent closeout commit contains documentation and its test log only; it does not replace or change that runtime baseline. The closeout commit ID is reported with delivery rather than embedded as a circular self-reference.

The immutable Git commit supplies exact content for the whole tracked repository. Useful tree anchors at that commit:

- `geodata/`: `c52f2123e18cf6cf56c783fd88fc0c5d9c2efb1a` — projection, source/cache, network, chunks, shorelines, building placements, stores, navigation/migration/boundary preparation.
- `models/`: `cb9fe83c58e94d804ce1612edb68839aa998d2a1` — established model/architectural assets.
- `cc/`: `d393357963c1034e88389673330d45a6ed93927b`; `tools/creator/`: `73285a9e2638992c65e614cb95b7d86b480e2f11` — character/creator assets and tooling.
- `index.html` Git blob: `798e73fd3c49bbedf47ba83b591634f749bf51e6`; SHA256: `1845f1d0460f2a9bf21c0a22a0671c6f8c7920c40a09580dbd4aa59cc3a90513` — full bundled playable runtime and unchanged flags/controls.

Git tree/blob object IDs are Git content identities; they are distinct from the document SHA256 recorded by the browser test. These anchors establish preservation/review points, not a claim that every protected feature is complete or bug-free. Browser saves are external to Git: no save contents were snapshotted, reset, migrated or committed during closeout.

### Protected systems and change gates

1. **Geography:** `geodata/`, `realmap.html`, `tools/brickell-world.js`, `tools/port-world.js`, `tools/port-collision.js`, `tools/city-water.js`, `tools/city-map.js` and `tools/miami-map-view.js`, plus their bundled implementations. Preserve existing projection/OSM identity, roads/blocks/bridges, terrain/shoreline, coordinate transforms, map identity and water levels. Do not regenerate data or use an architectural change to silently move geography.
2. **Architecture:** `models/cyber/`, `tools/architecture-library.js`, `tools/mapped-buildings.js`, original building identities, materials, neon/lighting, templates, instancing and placement records. Phase 2 must review affected identities and asset/frame provenance before a scoped approved architectural change; no generic replacement, distortion or blanket rebuild follows from handoff.
3. **Characters and placements:** `models/`, `cc/`, `tools/creator/`, `tools/character-placement.js`, `tools/skydeck-staff.js`, `tools/skydeck-guests.js` and the character/animation/input/save code in `index.html`. Preserve imported appearances, gameplay/lore, current placements and Skydeck navigation. No NPC activation, character edits or migrations are included in Phase 2 permission.
4. **Stores/interiors:** `geodata/ground-floors/`, `geodata/walkin-stores/`, `tools/ground-floors.js`, `tools/business-interiors.js`, `tools/walkin-stores.js` and original interior/door runtime. Preserve functional storefronts, room/door identity, parent ownership, materials, interaction and collision support. Any change affecting entry/transfer/streamed rooms must satisfy the Phase 3 gates and PERF-02.
5. **Police:** `tools/police-world.js`, `tools/police-command.js`, `tools/police-events.js`, `tools/police-war-response.js`, `tools/port-police-hq.js`, police models and bundled APIs/behavior. Preserve current perception, dispatch, faction/lore, persistence and route behavior; known issues stay recorded under Phase 8/12, not silently fixed as architecture work.
6. **Helicopter:** `tools/scallywag-shuttle.js`, helicopter/helipad assets and data, Skydeck/bar cast dependencies and existing bundled helicopter controls. Preserve route/pad identities, boarding, flight/camera behavior and floor-request protection. No aerial-routing rewrite is authorized.
7. **Flags, gameplay and data:** exact `NPCS_ENABLED=false, VEHICLES_ENABLED=false`; no citywide NPC/vehicle enablement, faction/combat/mission change or save reset. Keep the legacy grid and both geographic cache policies available.

For any later approved change, compare against this baseline, enumerate the smallest affected source/bundled/asset files, preserve unrelated content, run the geographic gate and affected system tests, and record a new scoped checkpoint plus rollback. Baseline protection does not freeze all Phase 2 architecture forever; it requires explicit scope and evidence before changing protected content. Avoid a broad synchronizer/refactor that rewrites unrelated modules.

## Development mode and rollback

Serve the repository root. On local port 8000:

- Geographic development world: `http://127.0.0.1:8000/?layout=geographic`.
- Existing grid rollback: `http://127.0.0.1:8000/?layout=legacy`; `/` without a geographic query also keeps the default grid.
- Geographic surface-policy rollback: `http://127.0.0.1:8000/?layout=geographic&surfaceCache=off`. This keeps the same geography while disabling surface release, cooperative yielding and speculative prefetch.

Use the same query paths on another server port, such as 8001 used for isolated validation. URLs document supported modes; this closeout does not start/reconfigure a server, load a browser save or claim a server is currently listening. Do not switch origins/ports and assume origin-local saves moved with the URL.

The current surface cache is preserved unchanged: eight unprotected cold surface cells, conservative visible/player/camera/full-build/demand/helicopter pins and recent-use grace, with 12 bounded speculative data entries and at most one speculative fetch. Only exclusive hidden surface geometry can be disposed; mapped buildings, interiors, collision indexes, floor JSON, templates/materials/textures remain retained. These are targeted bounds, not a cap on total city memory. See Phase 1D for exact ownership/lifecycle and measured trade-offs.

## What the foundation evidence establishes

- Geographic and legacy boot, existing local metre coordinate system and geographic active-map/world identity were verified in Phase 1A. Existing working cyberpunk assets/systems remain recognizable; source-preservation checks delimit changes.
- Phase 1B/1C preserve original OSM nodes/direction/layers/access in inactive navigation preparation, distinguish profiles and review all 158 location records. All approved destinations remain null; no territory ownership or live route grants were assigned.
- Ten representative player-size path/connector/entrance/lobby cases pass. Skydeck direct waypoint links remain held; no change was made to the authored planner. Representative tests do not certify all routes, sizes, speeds or vertical situations.
- Phase 1D paired 1280×720, three-lap tests matched visible geometry/draw calls/triangles at all 24 stops and matched all physical records. Surface buffers fell 55.5% at return; measured worst streaming gap fell 167.3→117.2 ms. Revisits incurred up to 26 ms rebuild wait. These observations do not approve proposed budgets, prove general cold speedup or certify a GPU plateau.

## Transferred conditions and phase ownership

The full register defines evidence, hold and exit conditions by stable ID. Lead assignments include:

- **Phase 2 Buildings and Architecture:** GEO-01/02 — supported source/coverage/width/frontage review, unfilled lots and existing asset/room-fit constraints.
- **Phase 3 Interactive Buildings and Interiors:** INT-01 — approved entrances, old transfers and functional vertical/interior access.
- **Phase 4 NPCs and Population:** NAV-01/02, ACCESS-01/02 — source-node/access contract, held Key and mainland–Port foot routes, complete multi-size physical/streaming acceptance before any live adapter.
- **Phase 5 Hover Vehicles and Transportation:** ACCESS-03, NAV-04, MIG-02 — lawful vehicle/hover/metro routing, aerial/pad envelopes and station identity/destination review.
- **Phase 6 Factions and Territory:** TERR-01, MIG-01 — measured official boundary registration/ownership and HQ/home/patrol identities; preserve current data pending approval.
- **Phase 8 Autonomous Police and Surveillance:** ACCESS-04, MIG-03 — explicit scoped police permissions, dispatch compatibility and source-backed jail/cell/agency anchors.
- **Phase 11 World Persistence and Environmental Systems:** VERT-01/02, MIG-04/05 — vertical/datum decisions, coordinated underground instances and versioned user/save migration safeguards. Phase 7 owns pickup acceptance, Phase 10 activities and Phase 9 future mission anchors within MIG-04; later lead numbering never waives earlier prerequisites.
- **Phase 10 Nightlife and Activities:** NAV-03 — validate existing authored Skydeck planner connections without substituting unsafe direct links.
- **Phase 12 Optimization and Playable Release:** PERF-01/02/03, QA-01 — unapproved/unmet budgets, retained mapped/shared/interior resources, longer GPU/heap/hardware/failure evidence and unrelated historical fixtures/release infrastructure.

No assigned dependency is marked approved by this handoff. Existing flat vertical approximations and water offsets remain unchanged, not newly surveyed/accepted. Bridge/tunnel support, access restrictions, territory polygons, pending migrations and live-system capacity remain gated for their consumers even if the owning phase is later in the roadmap.

## Closeout verification

On November 8, 2026, the existing geographic suite was rerun against protected baseline `4dc3b90`: **23/23 checks passed**, including explicit baseline preservation. [Fresh regression log](validation/phase-1-closeout-regressions.txt). Protected HTML, geodata, models and creator content remained byte-identical through testing. The cache lifecycle regression and exact-collision-probe regression also pass. The read-only Phase 1D comparison passes against its existing paired evidence; no fresh browser traversal or new performance measurement was performed during this documentation-only closeout.

Reproduce from the repository root using the existing geographic Python environment:

```sh
../work/geo-env/bin/python tools/run-geographic-checks.py --baseline-ref 4dc3b90
node tools/test-geographic-surface-cache.cjs
node tools/navigation/test-physical-probe.cjs
python3 tools/navigation/compare_phase1d.py
```

Existing Python dependency requirements and versions are recorded in Phase 1A. The 23-check gate is focused geography validation, not an all-game release suite. The four historical unrelated fixture failures and optional asset/release issues remain QA-01. No tooling/runtime dependency was installed or changed for closeout.

Documentation-only scope can be reviewed with:

```sh
git diff --name-status 4dc3b90 HEAD
```

Only this closeout, the dependency register, roadmap update and documentation test log belong to this handoff. No protected runtime, source geographic data, model, flag, saved placement or prior phase evidence was modified.

## Can Phase 2 safely begin?

**Yes, conditionally, after separate authorization for Phase 2 Buildings and Architecture.** A safe first scope is inventory/identity review, source-backed lot/frontage/fit review and a preservation/acceptance plan for explicitly named architectural work. Reuse the existing city and functioning stores; do not begin with geography regeneration, generalized asset replacement, live traffic/population or new faction/police behavior.

Before a proposed architectural edit, identify GEO-01/02, INT-01 and PERF-01/02/03 dependencies and any affected navigation/vertical/placement/ownership gate. If it needs unapproved coordinates, boundaries, access, water levels, shared-resource disposal or gameplay changes, hold that specific edit or request a separate concrete scope. Keep the rest of approved work independent. Stage small reviewable diffs and verify preservation and relevant regressions before accepting them.

**Phase 2 has not started in this closeout.** No new gameplay, geography, architecture, character, store, police, helicopter or mission implementation is included. Phase 1 is conditionally closed as a development foundation, not fully complete or release-ready.
