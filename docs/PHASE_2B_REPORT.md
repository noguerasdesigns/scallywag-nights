# Phase 2B — Four-Building Architectural Refinement Pilot

Date: November 8, 2026. Protected runtime: `4dc3b90`. Inspection checkpoint: `9588f65`; [Phase 2A audit](PHASE_2A_ARCHITECTURE_AUDIT.md), [roadmap](ROADMAP.md), [conditional closeout](PHASE_1_CLOSEOUT.md), [open dependencies](OPEN_DEPENDENCIES.md).

## Scope and four-building change list

Only these four existing building IDs can instantiate the passive facade layer. Existing mapped geometry, footprints/heights/upper UVs, room/door geometry and logic, furniture, business identities, original shared materials/assets, geography, water, characters, vehicles, police, helicopter, factions, missions and saves are preserved.

- **Brickell commercial `w436125650:0`:** paired slim entrance fillets, two-level portal lintel, and an owned address plaque reading **1230**. The number comes from the existing cached `addr:housenumber`; the existing commercial sign/room and bank-use context remain unchanged. Existing warm material vocabulary supplies the accent; no new light or transparent window.
- **Brickell residential `w255188232:0`:** three-rib sill panels on each existing opaque sill, slender outer uprights and a small passive **RESIDENTS** plaque. No new retail use, room, aperture or entry trigger.
- **Downtown commercial `w1179066271:0`:** fins over the existing opaque door-header/spandrel area, a horizontal retail datum and a passive **COMMERCIAL** plaque. The unusually tall base remains at its original height; no extra storey or new room is invented.
- **Downtown residential `w435374802:0`:** paired side piers, layered inset sill panels and a passive **RESIDENT ENTRY** plaque. The inset faces are offset 4 mm to avoid coplanar z-fighting. Existing room, furniture and resident sign remain intact.

Each has at least two distinct geometric decorative features plus a passive plaque. Residential/commercial identities are not reassigned. No other business, skyline, PortMiami building or landmark is included.

## Baseline capture and use/proportion evidence

[Source baseline](validation/phase-2b/source-baseline.json) records exact source footprints/heights/base/lobby data, cached use/address evidence, protected tree identities and source SHA256s. [Initial 24 baseline captures](validation/phase-2b/initial-before-views.json) preceded architectural edits; [matched-size baseline repeats](validation/phase-2b/before-views.json) use the exact same Git-derived game document after fixing the outer screenshot viewport. Both sets use the unchanged game document SHA256 `1845f1d0460f2a9bf21c0a22a0671c6f8c7920c40a09580dbd4aa59cc3a90513`. Standard/maximum-size normal player door tests also preceded architectural implementation. Later minimum-size and cache-off baseline checks use an exact Git-derived copy of that same document, not the changed runtime.

The inspector advances **normal gameplay** for 50 frames at each standing pose: real player physics, first-person camera, environment, store streaming and door controllers. It then freezes that settled frame for an unretouched screenshot. Actual `13.0clear` and `22.0clear` environment keys and light intensities are recorded, correcting the paused-environment limitation of Phase 2A. Each building has front, oblique and street-context views at both times: 24 pairs. Original pre-edit screenshots are retained separately; paired gallery screenshots are fixed at 1280×900 including the test controls, with the game render viewport fixed at 1280×720. Fixed 1280×720, DPR 1, default original shadow/material pipeline and full effect scale 1 are retained. The QA fixture suppresses automatic resolution adaptation solely to keep paired measurement quality fixed; production adaptation/settings are untouched. Memory-only localStorage forwards zero writes to user saves.

The Brickell residential six-metre front viewpoints intersect the neighbouring building footprint. The source-footprint/collision checks rejected those positions. A clear four-metre front/oblique alley position and a real alley-context position were used instead, with actual player/camera poses recorded. No wall was disabled, viewpoint placed through another building, or geographic object moved. All four buildings could be reliably inspected at these validated viewpoints.

**Short Downtown commercial:** rendered building 6 m, base 5.025 m, lobby 15×8 m with 4.905 m ceiling; existing opening 3×3 m. Cached OSM identifies a ground-level clothing shop (Lululemon, level 0, indoor room). This verifies cached commercial/retail use, not current real-world tenancy or a surveyed two-storey profile. The existing game room/name remains commercial; no brand replacement or height adjustment was made. Normal gameplay views confirm the shallow upper cap. Decoration articulates the already opaque header instead of resizing it.

Other openings: bank frontage 3×3 m, both residential entries 3×2.6 m, all existing double-slide leaves 1.5 m wide, original Y 0.03. Snapshot data records leaf dimensions/style, exact world/local collision boundaries, mapped render-buffer SHA256s, mapped/room collider signatures, furniture plans and original material properties. The same full-cell mapped geometry signatures also protect many non-pilot buildings sharing those material batches.

## Implementation files and resource ownership

Editable production change: **`tools/ground-floors.js`**, identically embedded in **`index.html`**. No cell regeneration, original asset write or global material edit. The broad city synchronizer was not run.

- `queueArchitecturalLobby`: retains its existing pending registration and calls the ID-guarded installer. All unapproved IDs return before allocating or changing anything.
- `PILOT_FACADES`: four explicit configurations and a bounded owner registry; no neighborhood-based matching, category-wide rollout or ID prefix rule.
- `pilotFacadeEnabled`: URL-only `facadePilot=off` rollback, without save writes or changes to population/vehicle flags.
- `pilotFacadePlan`: deterministic passive features inside the existing frontage depth envelope and outside the unchanged doorway/jamb clearance. No collider or interactive feature.
- `installPilotFacade`: creates one named root per approved building under its stable retained mapped-cell parent, separately from the live streamed lobby root. It reuses existing box geometry/trim/accent material references, groups box instances by material and creates only its own label plane/material/CanvasTexture through the existing sign factory. Original materials, texture settings and geometry are never mutated.
- `disposePilotFacade`: explicit owner-only teardown of instance buffers and owned label resources, never shared geometry/materials/textures. It is not hooked to general city eviction or the lobby unload loop.
- `pilotFacadeStats`: reports exact owners, attached/duplicate roots, instance counts and owned resource bytes for validation.

The parent remains retained under the Phase 1D mapped ownership policy. Lobby rooms may unload/reload at their existing distances; decorations neither reference nor recreate their state/furniture/door controller. Repeated queue calls reuse the same ID-owned root. At most four roots/label textures can be retained. Surface-cache trimming does not traverse or dispose this layer. No new general eviction or independent update timer is introduced.

The geometry uses the existing front trim depth envelope (local Z approximately −0.1025 to 0), stays below the current base boundary, and avoids the current door/jamb envelope. Plaques never replace or cover the original main identity signs. No transparent opening is added to an unmodeled space. No room/collision boundary is stretched to accommodate a feature.

## Door and collision method

The real player is driven by the existing movement keys through the normal loop; this is not a teleported “entry pass.” Tests start outside the proximity trigger, verify closed blocking with the actual swept resolver, approach until automatic opening, walk into the unchanged room, walk back out, leave the hold-open zone laterally along a clear frontage and wait for automatic reclosing. The residential alley prevents backing six metres straight into the neighbour, so actual exit/closure uses the real side passage. Controller timing and collision remain unchanged.

Supported endpoint envelopes derive from the existing creator height bases/range: minimum scale `121.92/210 ≈ 0.58057`, normal 1 and maximum `213.36/165 ≈ 1.29309`. Shields therefore span radii about 0.348–0.776 m and heights about 1.074–2.392 m. User-created recipes/models/saves are not edited. These are collision-envelope tests, not a new rig/appearance claim.

A preliminary minimum-size harness asserted a fixed −0.5 m closed-door stop threshold. It incorrectly marked the smaller body as failing although normal entry, exit and reclosing worked. The corrected QA assertion uses that body's actual radius and records the closed stop coordinate. The preliminary evidence is retained separately; it is not a production collision defect and no resolver/door rule was weakened. Standard/max baseline results were already passing.

## Validation and measurement protocol

[Paired gallery](validation/phase-2b/gallery.html) links all 48 unmodified screenshots. [QA inspector and reproduction](validation/phase-2b/README.md), [viewpoint provenance](validation/phase-2b/viewpoints.json), and [read-only acceptance comparison](validation/phase-2b/compare.py). The ignored `.baseline.html` is materialized from Git for exact pre-pilot checks, not committed as a duplicate game system.

For each cache policy, three sequential laps visit the four approved frontages, a distant source-road stop to unload their existing rooms, and Brickell return: 18 records per run, before and after. Each stop settles the normal player/gameplay and collects 300 warmed frame intervals. Captured loading time explicitly includes the 50-frame normal settling period, so it must not be compared directly with Phase 1D's stream-only metric. HTTP caches are not purged, GPU/thermal state is not isolated and heap estimates may reflect GC/shared-context variance. Absolute Phase 1 targets remain unapproved/unmet where previously recorded; this pilot does not claim release performance readiness.

The source-level pilot regression compares all original ground-floor code against `4dc3b90` after removing only the approved installer hook and appended pilot layer; every other original function remains exact. It compares all bundled runtime outside that section byte-for-byte and verifies protected data/assets/modules are unchanged. It tests four exact IDs, unknown-ID no-op, aperture/depth bounds, 50 repeated installs, shared-reference preservation, URL rollback and exclusive teardown. Existing ground-floor and store/collision checks remain required in addition to the 23-check geographic suite.

## Rollback and scope boundary

Immediate visual rollback: `?layout=geographic&facadePilot=off`. This disables only pilot creation in a fresh game document; original rooms/doors and the Phase 1D surface cache stay intact. Existing independent surface rollback remains `?layout=geographic&surfaceCache=off`; combine both parameters if needed. Legacy grid rollback remains `?layout=legacy`. No rollback clears or migrates saves.

The isolated pilot runtime/test commit is **`ddf0e81`**. For code rollback, review and run `git revert ddf0e81`, then run the geographic and affected architecture/store tests. Do not reset the repository or restore all of `index.html` from an old commit, which could discard unrelated subsequent approved work. Baseline inventory/screenshots remain historical evidence.

No additional business, skyline or PortMiami batch has started. All Phase 1 access/navigation/vertical/territory/migration/performance dependencies remain held. The existing bright lobby/interior appearance is observed in normal day/night captures but intentionally not changed: lighting, rooms and shared materials are outside this pilot. Any future change there needs separate approval.

## Recorded results and acceptance limits

- **PASS — protected appearance/function:** all 24 paired views have identical original mapped geometry, material properties, door/base specifications, furniture plans and collision signatures. Day/night environment, camera poses and full render quality match. Gallery evidence covers all four buildings and three angles.
- **PASS — actual player movement:** all 12 post-change minimum/normal/maximum envelope cases enter, exit, open and reclose correctly, with zero unsupported or headroom samples. Eight normal/maximum and four corrected minimum baseline cases also pass.
- **PASS — regression:** [23 geographic checks](validation/phase-2b/geographic-tests.txt) and [affected facade, store, ownership and surface-cache checks](validation/phase-2b/affected-tests.txt). [Evidence comparison](validation/phase-2b/compare.py) passes. The historical surface-cache source-preservation assertion now excludes only the separately approved exact pilot hook/namespace; original cache/collision tests remain intact, and the new pilot test independently checks all other protected source against `4dc3b90`.
- **PASS — bounded ownership:** all three laps in both cache modes retain exactly four attached roots, zero duplicate roots, 27 box instances and 12 drawable objects. Owned instance/plane buffers total **2,288 bytes**, plus four 512×64 label textures (524,288 base RGBA bytes before mipmaps/driver overhead). Shared boxes/materials are not counted as newly owned. No missing decoration was observed on return. Exclusive teardown and shared-reference preservation pass the ownership regression.
- **PASS — actual URL rollback:** [fresh-document rollback capture](validation/phase-2b/rollback.json) records `enabled:false`, zero roots, zero owned buffers/textures and zero forwarded persistent writes. Original room, door, materials and collision signatures match the baseline.

[Raw performance summary](validation/phase-2b/performance-summary.json) and four before/after cache-run JSON files retain all 72 traversal records. With surface cache enabled, warmed medians stay approximately 16.7–16.9 ms; p95 ranges change from 17.4–33.8 to 17.3–33.7 ms. Worst paired p95 increase is **0.9%**, within the proposed 5% guard. Maximum load-plus-settle changes from 1398.9 to 1405.0 ms. Final matched return rises from 1,950 to 1,961 draw calls and 415,078 to 415,408 triangles, with exactly 2,288 extra unique geometry-buffer bytes and four extra textures; shader program count stays 79.

**HOLD — cache-disabled frame-time acceptance:** p95 ranges are 17.3–33.6 ms before and 16.8–33.8 ms after, but lap 2 Brickell return changes from 17.7 to 33.3 ms (**88.1%**). This exceeds the proposed 5% paired guard. Maximum load-plus-settle decreases from 2761.9 to 2560.8 ms, but this does not cancel the failed frame-time guard. Final return adds the same 11 calls, 330 triangles, 2,288 buffer bytes and four textures. Program counts vary between sessions (79 versus 60), demonstrating that these browser runs are not isolated GPU compilation/thermal trials. The evidence does not establish causation or performance approval. No quality reduction, speculative cache disposal or timing-driven gameplay change was made to mask this result.

Cache-enabled final heap estimates are about 1.001 GB before and 1.078 GB after; cache-disabled estimates are 0.996 GB and 1.012 GB. These GC-dependent whole-page estimates exceed the tiny deterministic owned additions and cannot establish a heap plateau or exact GPU memory cost. Decoration counts/owned bytes do not grow across laps; existing global retention/performance dependencies remain open. Additional controlled profiling is required before claiming the full performance criterion satisfied.

**Delivery status:** the authorized four-building implementation, visual/door/collision checks and bounded-resource tests are complete. Overall Phase 2B performance acceptance remains conditional because of the cache-disabled outlier and whole-page measurement limits. Do not expand this pilot or begin another architecture batch without separate approval.
