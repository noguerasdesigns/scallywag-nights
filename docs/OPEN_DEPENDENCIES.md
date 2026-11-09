# Open Dependencies — Conditional Foundation Closeouts

Recorded November 8, 2026 against protected baseline `4dc3b90f75b0ffa60b7d71e9ef15e84fb598c8ec`. Authority: [ROADMAP.md](ROADMAP.md), [Phase 1A](PHASE_1A_REPORT.md), [Phase 1B](PHASE_1B_REPORT.md), [Phase 1C](PHASE_1C_REPORT.md), [Phase 1D](PHASE_1D_REPORT.md), and [development audit](DEVELOPMENT_AUDIT.md).

**All unresolved items below remain OPEN / HELD; C2-01 records only its explicit four-ID resolution.** A lead phase is an administrative assignment, not approval, a person assignment or permission to implement. Consumer phases must satisfy their prerequisite before the dependent feature; a later-numbered lead does not permit an earlier consumer to proceed unsafely. Pull a prerequisite forward only under separately approved scope, otherwise hold that feature. Close an item only with linked evidence, explicit disposition/approval where required, preservation checks and a recorded commit. Keep its ID and history after closure.

## Geography and architectural data

### GEO-01 — Geographic coverage, widths and source uncertainty

**Lead: Phase 2 Buildings and Architecture. Consumers: 3, 4, 5, 8, 9, 12.** Existing cached context is broader than physically validated playable coverage. Some widths/use classifications and support profiles remain inferred. Minimap/data identity is confirmed, not exhaustive zoom/shoreline/street-level acceptance. Phase 1 did not certify every building approach or all real Miami geography.

Exit: document supported coverage and provenance per affected architectural section, review source widths/frontage/road-water separation and representative map zooms, and retain unsupported areas as held. Do not regenerate source data, expand the city or change passing shorelines merely to close this record. Evidence: Phase 1A limitations, Phase 1B vertical/source audit, Phase 1C physical limits.

### GEO-02 — Unfilled lots, room fits and architectural review

**Lead: Phase 2. Consumers: 3, 4, 5, 10.** Port source lot `w435882523` (~22.39 × 17.22 m) cannot fit a suitable existing unscaled original model. The nearby 120 m route has no confirmed actual collision defect. The roadmap also retains 580 mapped footprints without a safe new-room fit, partly inferred building uses and review beyond the ten-building pilot.

Exit: review each affected lot/asset identity and spacing against verified footprints; approve a disposition without stretching or deleting existing models. Room-fit/entry behavior belongs to Phase 3. Do not treat a source-footprint warning as a rendered obstruction or force a building into the lot. Evidence: Phase 1C §2; roadmap Phases 2–3.

### INT-01 — Entrances, old transfers and vertical interiors

**Lead: Phase 3 Interactive Buildings and Interiors. Consumers: 4, 5, 9, 10, 11.** Three external approaches and two fitted lobbies passed representative probes; that is not all entrances or transfers. Older interiors use a separate transfer system; new elevator/stairwell details are not certified working floor travel. Door-lock permission, camera/entry clearance, portal/room persistence and all-size support remain incomplete.

Exit: preserve existing door/store identities and test each proposed connector/transfer, locks, support, headroom, camera and stream return before admitting navigation. Do not rebuild functioning stores to standardize them. Evidence: Phase 1C §2; development audit; roadmap Phase 3.

## Navigation and access

### NAV-01 — Common source-node routing contract

**Lead: Phase 4 NPCs and Population. Consumers: 5, 8, 9.** Preparation uses original OSM IDs, directed edges, layers and access provenance; live adapters remain inactive. Unknown/conditional access, turn-restriction completeness, crossing/sidewalk continuity, ambiguous snaps and coverage failures are not approved. Missing OSM tags/relations are not permission. Separate pedestrian, road/ground-hover and aerial profiles remain required; never connect layers by rounded XY alone.

Exit: approved profile/access/condition/turn semantics, deterministic route tests, explicit off-network anchors, physical coverage and failure/stream-boundary acceptance. Reuse existing components through a reviewed adapter; do not replace police/shuttle logic or activate legacy grid walkers. Evidence: Phase 1B contract; Phase 1C §§1,6.

### ACCESS-01 — Brickell Key destination-only bridge

**Lead: Phase 4. Consumers: 5, 8, 9.** Ways `w38997223` / `w38997220` carry `access=destination`. The 995.452 m geometry probe passes, but no authorized-destination context is approved.

Exit: source-backed, reviewed purpose/way-scoped permission plus the applicable profile and complete physical acceptance. Keep `runtimeEligible:false` until all gates pass. Do not relabel the bridge public to force success. Evidence: Phase 1C §1; preparation access review.

### ACCESS-02 — Mainland–PortMiami pedestrian corridor

**Lead: Phase 4. Consumers: 3, 8, 9.** The 4,912.642 m source-node route is topology only. Representative start/Port/lot segments and the 21.496 m source connector pass a 0.6 m-radius, 1.85 m-high body probe; the entire route, crossing/sidewalk continuity and destination permission are not certified.

Exit: full route and approved entrance/activity connectors, multi-size clearance/support, direction/layer/access and unloaded-boundary/failure tests. No fabricated coordinates or unauthorized shortcut. Evidence: Phase 1C §§1–2; identical Phase 1D physical records.

### ACCESS-03 — Mainland–PortMiami road/hover and metro

**Lead: Phase 5 Hover Vehicles and Transportation. Consumers: 8, 9.** Road/ground-hover access remains restricted/disconnected in preparation. Tunnel exclusion, direction, vehicle envelope, bridge approach/clearance and turn legality cannot be bypassed by hovering. Legacy metro identities/placement/boarding require migration review (MIG-02).

Exit: source-supported authorized routes, actual vehicle-size physical validation and vertical data, approved transport anchors and safe boarding/arrival/reload tests. No live ambient vehicles or traffic activation under this closeout. Evidence: Phase 1B profiles; Phase 1C §§1,3,6.

### ACCESS-04 — Police-specific permissions and dispatch compatibility

**Lead: Phase 8 Autonomous Police and Surveillance. Consumers: 5, 6, 9.** A police name/HQ/faction label is not access authority. No police grants are shipped by Phase 1 preparation. Existing rounded/bidirectional live navigation is functioning legacy behavior, not a certified legal road graph; stale API aliases, approximate labels, maximum-pool/long-distance arrival and unit dressing remain audit issues.

Exit: reviewed explicit source authorization and individual way scope, unchanged required direction/physical rules, approved dispatch adapters and route/arrival/return/model/perception regressions. Do not rewrite police behavior or grant a global private-road override. Evidence: Phase 1C §§1,6; roadmap Phase 8; development audit.

### NAV-02 — Full body clearance and unsupported transitions

**Lead: Phase 4. Consumers: 3, 5, 7, 8, 10.** Representative scale-1 sampling is not swept citywide/all-speed/all-size/stair/jump/flight certification. Approved sidewalks, crossings, off-network activity/entrance links, missing collision/support surfaces and chunk-failure behavior need consumer-specific acceptance.

Exit: test actual collision envelopes and complete paths at supported sizes/speeds, including unloaded boundaries and failure handling; record any untested/blocked transition as held. Existing passed probes must remain passing. Evidence: Phase 1C §2 limitations and §6 acceptance plan.

### NAV-03 — Skydeck activity connector safety

**Lead: Phase 10 Nightlife and Activities. Consumers: 4, 3.** Straight links between existing waitress waypoints have 279 collision and 111 headroom findings. These are not the existing authored A* planner's output and do not establish that it fails. Existing Skydeck navigation is protected.

Exit: reuse and validate authored planner detours/body clearance before any future activity adapter; do not simplify to direct links or alter walls/behavior as a closeout fix. Evidence: Phase 1C §2; Phase 1D identical physical results.

### NAV-04 — Aerial corridors and landing envelopes

**Lead: Phase 5. Consumers: 8, 9, 12.** No new aerial edges/corridors are approved. Existing helicopter pads/planner remain working protected systems; hover road mode cannot silently become unrestricted flight. Obstacle/altitude/landing clearance, pad authority, stream approach/abort and safe failure need distinct acceptance.

Exit: approved corridor/pad envelopes and streamed obstacle/landing tests without invented heights or rewritten helicopter behavior. Evidence: Phase 1B aerial contract; Phase 1C §6.

## Vertical geography and environment

### VERT-01 — Terrain, bridge deck and tunnel profiles

**Lead: Phase 11 World Persistence and Environmental Systems. Consumers: 2, 3, 4, 5, 8.** No surveyed DEM/deck profiles are established by preparation. Across 330 bridge-tagged ways: zero `ele`, `height`, `bridge:height`, `maxheight:physical`; two `maxheight` and two `incline` tags. These tags are not complete measured profiles. The 131 tunnel-tagged ways do not establish playable interiors, approaches or headroom. Existing flat support and OSM layers remain approximations, not newly accepted surveys.

Exit: acquire verifiable profiles or explicitly approve limited approximations with scope/error/headroom/support acceptance. Consumers must hold affected routes until this prerequisite is satisfied, even if Phase 11 otherwise occurs later. Never invent deck/tunnel heights. Evidence: Phase 1C §3; vertical-review JSON.

### VERT-02 — Connected-water datum decision

**Lead: Phase 11. Consumers: 2, 3, 5, 12.** Bay -0.08 m, tidal river -0.35 m and horizon -0.5 m remain unchanged; river/bay difference is 0.27 m. Connected polygons do not prove a common accepted physical datum.

Exit: an explicit owner-approved datum/profile decision supported by source evidence and shoreline/bridge/floor regressions before any elevation change. Preserve current levels and passing shoreline geometry meanwhile; do not lift terrain to hide water errors. Evidence: Phase 1B §3, Phase 1C §3.

## Territory and location migration

### TERR-01 — Official boundary registration and ownership

**Lead: Phase 6 Factions and Territory. Consumers: 4, 8, 9, 11.** The owner's uploaded territory drawing is a pending reference. No approved geographic polygons/control-point registration or assigned ownership was created; the preparation registry remains empty. Live grid rectangles and legacy faction/alliance conflicts remain historical audit findings, not official Miami ownership.

Exit: register the actual source with provenance/hash, measured source/world controls, residuals, ring/hole/overlap tests and explicit ownership approval. Then separately authorize any faction/perception migration. Never invent boundaries or infer approval from legacy rectangles/heuristic homes. Evidence: Phase 1B §4; roadmap Phase 6; development audit.

### MIG-01 — Gang HQ, homes and patrol identities

**Lead: Phase 6. Consumers: 4, 8, 9, 11.** Of 158 reviewed records, 30 have existing nearest-building/road heuristics requiring approval and five are runtime-selected HQ identities. Existing transforms are observations, not authoritative turf or approved destinations.

Exit: resolve actual selectors and stable instances, approve source-backed destinations individually, preserve IDs and prevent double transforms; never overwrite affiliation or user placements to make an anchor fit. Evidence: Phase 1C §4 and migration-review JSON.

### MIG-02 — Metro/station and transport destinations

**Lead: Phase 5. Consumers: 8, 9, 11.** Seven station records have exact-name cached candidates; Brickell modes/platforms and Government Center multiple nodes are unresolved. Eighth Street lacks an exact-name match. Legacy route/deck data is not automatically geographically migrated or vertically accepted.

Exit: verify station/mode/platform/entrance identity and source coordinates, then approve transforms and physical access. No guessed aliases or nearest-station substitution. Save migration requires MIG-05. Evidence: Phase 1C §4.

### MIG-03 — Jail, cells and police anchors

**Lead: Phase 8. Consumers: 3, 5, 9, 11.** No verified cached prison POI destination was found. Jail bounds/cells/dispatch/agency families cannot be relocated by guessed coordinates or an unrelated building label.

Exit: approved source-backed site, coherent interior/vertical access and transfer/return identity tests; preserve old IDs and held placements until individually approved. Evidence: Phase 1B inventory; Phase 1C §4.

### MIG-04 — Pickups, hatches and activities

**Lead: Phase 11 for underground/instance coordination. Consumers and action owners: Phase 7 pickups; Phase 10 activity anchors; Phase 3 interiors; Phase 9 mission anchors.** Twelve pickups have proposed rigid transforms from unique original footprint containment; original Y is retained but actual support is unverified. Underground hatches/cells and dynamic activity families lack a coherent approved instance/vertical plan. Proposals are not applied.

Exit: verify location by identity/source/support and obtain individual destination approvals within the responsible consumer phase; coordinate hatches with VERT-01 and interior ownership. Do not invent coordinates or migrate an unrelated gameplay family in an architectural change. Evidence: Phase 1B 158-entry inventory; Phase 1C §4.

### MIG-05 — Persistent/user-created placements and double migration

**Lead: Phase 11. Consumers: 3, 4, 5, 6, 7, 8, 9, 10.** Review totals: 43 already-integrated frames, 30 heuristics, five runtime identities, 19 source-backed proposals and 61 pending-source/instance records (158 total). The 43 integrated frames (35 doors + eight tower activities) must not be transformed twice. Every approved destination remains null; source-backed candidates are not approvals. Dynamic saves cannot be exhaustively inferred from source; origin-specific stores and family records remain separate.

Exit: approved instance inventory and versioned migration/export/restore plan, immutable ID/frame tracking, no-op and rollback tests, explicit consent/scope for user-data changes. Preserve current saves and placements; no resets or automated migrations are authorized here. Evidence: Phase 1C §4; roadmap Phase 11.

## Performance, retention and validation

### PERF-01 — Cold streaming, target budgets and future simulation headroom

**Lead: Phase 12 Optimization and Playable Release. Consumers: 2, 3, 4, 5, 8, 10, 11.** Phase 1D measured a 117.2 ms worst stream RAF gap and 1,334.7 ms maximum readiness versus proposed 100/1,000 ms targets. Warm rebuild wait reaches 26 ms. Phase 1C desktop CPU/frame/heap/buffer targets remain proposals, not accepted budgets. Fixed 1280×720 camera traversal does not certify 1080p, live AI/traffic, all hardware or maximum coverage.

Exit: explicit budget approval, measured cold/warm profiles, supported hardware/quality conditions and bounded live-system budgets before activation. Pull forward profiling under approved scope; do not degrade visuals or turn on populations to claim readiness. Evidence: Phase 1C §5; Phase 1D matched measurements.

### PERF-02 — Protected mapped/shared/interior retention

**Lead: Phase 12. Consumers: 2, 3, 5, 11.** Surface-only management is protected and reversible; 149 floor/parent cells and 93 mapped groups remain retained on the measured route. Non-surface buffers remain 337,889,852 bytes. Mapped groups own lobby attachments and persistent collision/index associations; templates/materials/textures are shared. No safe whole-chunk eviction contract or allocation-isolated heap analysis is established.

Exit: explicit render/interior/collision/template ownership and reconstruction tests plus heap attribution before any further eviction. Never recursively dispose a chunk or shared resources. Preserve the existing eight-cold-surface-cell policy, 12-entry data-only prefetch, pins and URL rollback pending separately approved changes. Evidence: Phase 1D ownership report/cache tests.

### PERF-03 — GPU plateau, long-session and failure evidence

**Lead: Phase 12. Consumers: 4, 5, 8, 11.** CPU geometry buffers/mesh endpoint counts are stable across three Phase 1D laps. GPU geometry resource endpoints 3,813 → 4,306 → 4,311 do not certify a complete plateau or attribute individual uploads/disposals. No GPU byte/timer, forced-GC isolated heap, thermal control, extended failure traversal or release-device coverage was captured. The paired benchmark is not a universal speed claim.

Exit: longer identical-condition traversals with allocation/disposal attribution, GPU timing/resource stability, network/load-failure and sustained-session/device evidence. Keep speculation bounded and working collision/interior/helicopter references pinned. Evidence: Phase 1D measurement limitations and raw before/after JSON.

### QA-01 — Historical fixture failures and release infrastructure

**Lead: Phase 12. Consumers: Phase 4 cast/model membership; Phase 7 character editor; Phase 8 Port HQ.** The audit records four unrelated failing harnesses (Bully, cast membership, character editor, Port HQ), an empty optional clothing asset and no full repository CI/release gate. The 23-check geographic pass does not resolve them. The old unavailable geographic-checkpoint dependency was repaired in Phase 1A and is not being reopened here.

Exit: reproduce each issue against an explicit baseline, assign actual code/fixture causes, repair only under approved system scope, verify asset loading and build a release gate. Do not rewrite protected characters/police to make unrelated fixtures green during closeout. Evidence: development audit; Phase 1A limitations; Phase 1D regression section.

## Conditions for the Phase 2 handoff

Phase 2 means **Buildings and Architecture**, not the external faction document formerly called “Phase 2” (official Phase 6). It can begin after separate authorization with inventory, lot/footprint/frontage/entrance review and scoped architectural acceptance using the protected baseline. Dependencies GEO-01/02, INT-01 and PERF-01/02/03 constrain changes. No road/water repositioning, generic architecture replacement, character/store/police/helicopter redesign, live navigation activation or implicit migration is included in that permission. New or cross-system work needs its own approved scope. This register assigns work; it does not implement it.

## Phase 2 conditional closeout and Phase 3A handoff

Owner accepts **ARCHITECTURE FOUNDATION COMPLETE — CONDITIONAL**. Protected runtime `ddf0e81`; inspection checkpoint `d2c17de`; Phase 2C validation `ef5db3e`. Citywide architecture and performance are not fully accepted. All preceding geographic, navigation, access, vertical, migration, territory and no-fit restrictions remain open and unchanged. The 580 no-fit structures retain their existing holds; no fabricated rooms/openings are authorized.

### C2-01 — Business sign occlusion — FOUR APPROVED IDs CORRECTED / VALIDATED IN PHASE 3A

**Lead: Phase 3A; consumers: future Phase 2/3 storefront batches.** Confirmed crossed lettering at `w435566455:0`, `w300462441:0`, `w467880487:0`, `w300232869:0`. Only these four existing stores are approved for the smallest safe sign/trim layering correction. Preserve original labels, business identity, layouts, doors, fixtures, collision and shared assets. Close only the four-ID defect after normal street-angle/day-night, multi-envelope/camera, stream/reload and regression evidence; no broader storefront clearance is implied. Phase 3A implementation `fe46cba` moves only each original label ahead of its trim; original 384 other business signs and all room/door/fixture/collision code remain exact. Twenty-four normal day/night paired views and 24 actual-player size/camera cases support the four-ID correction; reload/resource evidence is in PHASE_3A_REPORT.md. This resolves the four named sign-overlap cases only, not citywide storefront readiness. Historical evidence: PHASE_2C_REPORT.md C2-01.

### C2-02 — Bright interior surfaces — OPEN / DIAGNOSIS ONLY

**Lead: Phase 3; consumer: Phase 12. OPEN / CORRECTION HELD.** Phase 3B confirms sunlight reaches interior floors despite opaque room-shell blockers because default shadowing does not account for those obstructions: shadow maps are disabled and room floors/ceilings lack shadow eligibility. Eligibility flags alone did not correct it. Hemisphere light also contributes; a calibrated physical exposure model was not established. The tested blanket floor directional-light suppression was rejected: it removes valid frontage illumination, darkens other rooms and leaves inconsistent wall/furniture lighting. No production correction or global lighting change shipped. Preserve original floor colors, interiors and four signs at `fe46cba`. Evidence: [PHASE_3B_REPORT.md](PHASE_3B_REPORT.md), its 80 controlled views and shell-only ray limitations. A future separately approved local solution must preserve usable frontage light and pass day/night, neighboring-room, streaming and collision validation.

### C2-03 — PortMiami service identity signage — OPEN / HELD

**Lead: separately approved architectural identity work; consumers: Phase 3/8.** Generic service/resident signage and mapped-versus-clone metadata attachment gaps remain. Registry identities and police/security behavior are protected. No PortMiami implementation is authorized by Phase 3A. Evidence: Phase 2C exact facility bindings.

### C2-04 — Local skyline repetition — OPEN / HELD

**Lead: separately approved Phase 2 architectural work.** Only the specific approximately 77m Brickell and 89m Downtown `skyline:29` pairs are subjective repetition candidates; one `skyline:12` view remains held. No citywide palette/template edit or skyline rollout is authorized. Evidence: Phase 2C C2-04.

### PERF-2B — Strict passive-pilot performance acceptance — OPEN / HELD

**Lead: Phase 12; consumers: any architecture expansion.** Nine alternating runs did not establish a reproducible facade-specific cause. Strict 5% acceptance still fails one lap-2 on/off pair (+5.36%) and a longer warm pair (+89.47%). Do not waive the guard or repeat that benchmark without a new diagnostic hypothesis. Phase 3A may measure its own four-store implementation/resource cost; it cannot close global budgets, context/GPU/GC uncertainty or this hold. Evidence: PHASE_2B_PERFORMANCE_ACCEPTANCE.md.


## Phase 3 conditional closeout and Phase 4 preparation

Phase 3 is **INTERACTIVE INTERIOR FOUNDATION COMPLETE — CONDITIONAL**, protected runtime `fe46cba`. [PHASE_3_CLOSEOUT.md](PHASE_3_CLOSEOUT.md) associates Phase 3A player/camera/size evidence and Phase 3B streaming/regression evidence with that unchanged runtime. Preserve all **388 business records, 3,589 fitted lobbies, 580 no-fit holds**, original interiors, door controllers and four approved sign corrections. No citywide interior/navigation acceptance follows.

C2-02 remains unresolved. **PERF-2B remains separately OPEN / HELD**, alongside PERF-01–03; closeout does not pass the 5% guard or approve release budgets. C2-03/04 and every outstanding access, navigation, territory, vertical and migration dependency retain their IDs and gates above.

[PHASE_4A_PLAN.md](PHASE_4A_PLAN.md) is an approval-pending four-NPC plan, not live navigation. Its four source-backed storefront inspection anchors have no approved NPC spawn pocket or route. The sidewalk-only search selected distant PortMiami data and was rejected. NAV-01/02 and INT-01 require local access, full-body support/clearance and streaming validation before any slot becomes eligible. No route, faction ownership, Port permission or coordinate migration is approved. Citywide NPC/vehicle flags remain disabled; protected police/helicopter/Skydeck systems remain untouched.


## Phase 4A pre-activation findings

Implementation authorization does not grant unverified route access. [PHASE_4A_REPORT.md](PHASE_4A_REPORT.md) holds all four NPC slots at zero active actors. Raw cached sidewalk ways near all four storefront anchors were found, correcting the previous network-only search limitation, but no inspected local pedestrian way has explicit access metadata or a reviewed authorization context. NAV-01/02 and INT-01 remain open; source geometry is not physical admission. No prepared/live road graph, save or protected runtime changed.

The existing `tools/navigation/test_preparation.py` fails an old migration-inventory hash assertion for `index.html` and `tools/brickell-world.js`; both current files exactly match `fe46cba`. Retain this preparation-evidence drift under MIG-05 / QA-01 until a semantic review justifies refreshing provenance. Do not regenerate migrations or reset saves to make the fixture pass. All Phase 2B performance and other geographic/access/vertical/territory holds remain separate and unresolved.


## Phase 4A navigation-unblock evidence

[PHASE_4A_NAVIGATION_UNBLOCK.md](PHASE_4A_NAVIGATION_UNBLOCK.md) records four offline pedestrian-only source-segment candidates; no network rebuild or live admission. All are unapproved pending an explicit owner decision on the proposed way-scoped absent-access sidewalk policy. Complete ≤0.15 m sampled physical sweeps found continuous support at Y=0.06 m, but electronics has mapped collision/headroom failures. Boutique and robotics retain rendered-road-envelope overlap warnings. Every storefront connector remains null/unverified; two original inspection anchors are on rendered road polygons. NAV-01/02 and INT-01 remain held, with these specific findings replacing the earlier absence of physical evidence for the four bounded segments only. No larger route or all-size navigation is certified.

The migration inventory hashes accurately describe baseline `5fb397f`. Read-only semantic comparison shows identical extracted location literals and `geoTransform`/tower/anchor migration functions at protected `fe46cba`; three later cache/facade/sign commits explain the full-file hash drift. Inventory provenance and all 158 records remain unchanged; the old assertion still fails. No save/migration or runtime change follows. All performance, access, territory, vertical, no-fit and other dependency holds remain open.


## One-segment Phase 4A admission and pilot

Owner explicitly approved `PUBLIC_SIDEWALK_LOCAL_V1` only for way `w1060152486`, nodes `9740335714 → 11490984451`, the reviewed 20 m clipped segment and its midpoint. Separate `config/pedestrian-admissions.json` records the scope without changing OSM tags, network or preparation provenance. [PHASE_4A_SINGLE_NPC_REPORT.md](PHASE_4A_SINGLE_NPC_REPORT.md) records current-source verification, full physical admission, spawn exclusion, live B→A→B movement and three clean/revisit cycles for exactly one opt-in `civ_m1`. Default and legacy exclusion pass; citywide flags remain disabled.

This narrows the access hold for that exact segment only, contingent on runtime validation; no storefront connector or other route is approved. NAV-01/02 and INT-01 remain open beyond the sampled standard-body pilot. The other three slots, electronics collisions, boutique/robotics road boundaries, territory/vertical/migration issues and all existing geographic holds remain unresolved. Logic/animation CPU and frame/resource measurements are diagnostic; the proposed 1 ms movement-only budget and PERF-01–03/PERF-2B are not formally accepted. No Phase 4B or population expansion follows.


## Single-pedestrian refinement evidence

[PHASE_4A_PEDESTRIAN_REFINEMENT.md](PHASE_4A_PEDESTRIAN_REFINEMENT.md) records the same one-segment, default-off civilian with anticipatory braking, stable player-clearance waits, per-instance stride/cadence timing and one owned passive collision body. Front/side/rear normal-input tests keep separation and one actor identity; three cleanup/revisit cycles remove actor and body without duplication. The registry, source worker, route, source tags, geometry and assets are unchanged. No new access, other slot, connector or Phase 4B approval follows. Global performance and native foot-locking/IK acceptance are not implied by the bounded gait diagnostics.


## Phase 4A conditional closeout and Phase 4B planning

Owner accepts **SINGLE-PEDESTRIAN FOUNDATION COMPLETE — CONDITIONAL** at runtime `b41b96b`; see [PHASE_4A_CLOSEOUT.md](PHASE_4A_CLOSEOUT.md). This supersedes the earlier administrative pre-activation hold only for the exact admitted B1 segment, not the other technical findings. PUBLIC_SIDEWALK_LOCAL_V1 remains confined to w1060152486 / nodes 9740335714 → 11490984451 and one civilian. Original source hashes/tags, exact geometry, full physical admission, civ_m1 assets, awareness/passive collision, default-off activation and cleanup remain protected. NPCS_ENABLED=false and VEHICLES_ENABLED=false remain unchanged.

### POP-01 — Bounded population architecture and multi-actor acceptance — PLANNING / HELD

**Lead: Phase 4B. Consumer: Phase 12.** [PHASE_4B_PLAN.md](PHASE_4B_PLAN.md) proposes four slots maximum, Brickell two / Downtown two, one shared scheduler and explicit pending/active/held/hidden caps. It does not implement them. No linear CPU/memory scalability or four-actor acceptance follows from the single-pedestrian measurements. Private memory, worker peaks, shared-query costs, multi-rig cadence, NPC-to-NPC yielding, cancellation and matched frame-time tests need approval and evidence. Proposed budgets are unapproved; PERF-01–03 and the independent **PERF-2B strict 5% acceptance hold** remain open.

### POP-02 — Additional local route admission — UNAPPROVED / HELD

**Lead: Phase 4B. Consumers: NAV-01/02, INT-01, Phase 12.** Exact proposals and provenance are in the plan and its documentation-only candidate manifest. B2 boutique w856865193 retains its 0.095344 m² historical road-margin warning; D1 robotics w1060155524 retains 13.328831 m². Neither has new access or larger passive-body clearance acceptance. D2 w1119021874 / nodes 10234099499 → 10234099500 is an independent source-only Downtown candidate: absent access needs a separate owner decision, spawn Y is unknown and complete runtime physical/dynamic/streamed admission has not been performed. Offline land/road/water envelopes are not physical approval. Failed electronics w1077290135 remains excluded, with its contact/headroom failures unresolved. No automatic route substitution, connector or additional NPC is authorized.

All earlier geographic/access/layer/vertical/water-datum/territory and navigation holds remain. Preserve 158 migration records and original provenance, stale migration-inventory assertion under MIG-05/QA-01, all browser saves, 580 no-fit holds, 388 business records, 3,589 fitted lobbies, four protected signs and existing interiors. C2-02 interior sunlight/shadowing remains unresolved; rejected blanket directional suppression stays rejected. C2-03/04 remain held. No closeout or planning record waives these dependencies or authorizes Phase 4B implementation.


## Phase 4B Stage 1 — one-slot scheduling infrastructure

Separately authorized implementation `e7b30ce` introduces a common frame driver, exclusive pending-admission reservation and lifecycle coordination around accepted B1 only. See [PHASE_4B_STAGE_1_REPORT.md](PHASE_4B_STAGE_1_REPORT.md). CAP=1, default-off/legacy exclusion, exact PUBLIC_SIDEWALK_LOCAL_V1 record and NPCS_ENABLED=false / VEHICLES_ENABLED=false remain protected. This partially implements POP-01 infrastructure only; it does not approve the broader population plan, POP-02 routes, multi-actor collision/yielding, distance throttling or Stage 2.

Source-matched single-actor movement and repeated cleanup pass; no source/geometry/asset/save migration is made. Independent PERF-2B, PERF-01–03 and all earlier holds remain. The multi-world QA comparison crashed before exporting complete repeated measurements; root cause is unconfirmed, with repeated iframe/world retention a hypothesis. The QA harness now uses one game document per sample. Scheduler/private-memory attribution, worker peak, long-session/GPU stability and the proposed population budgets remain unaccepted. No renderer/cache ownership workaround is authorized here.


## Phase 4B Stage 2 — exact Downtown D2 approval and two-route implementation

Owner approves PUBLIC_SIDEWALK_LOCAL_V1 for **w1119021874, nodes 10234099499 → 10234099500, segment 5**, fractions 0.28377154323373266 → 0.7162284567662672, the exact 20 m centred clip and its midpoint only. [PHASE_4B_STAGE_2_REPORT.md](PHASE_4B_STAGE_2_REPORT.md) records the independently source-verified civ_m2 implementation. This supersedes the D2 access/implementation hold only for that exact preparation clip; it does not retroactively approve the earlier differently clipped planning coordinates or any whole-way/connectors.

POP-01 now has a two-slot shared driver and serialized admission coordinator, pending-space reservations, generation-safe cancellation and timeout settlement. POP-02 narrows only D2: B1's original record remains exact, two leaf records each allow one civilian, and global cap is two. Boutique/robotics margins and failed electronics remain held. Both routes pass scoped movement/player/cleanup checks; peer body/yield tests are synthetic, because the actual pockets remain over 1 km apart. No live peer-proximity or simultaneous two-actor rendering acceptance is implied.

Private resource cleanup, actor-independent source failure and default/legacy exclusion are tested. Non-preemptible decode/stream continuations may delay new admissions until safe settlement. Shared raw-source verification, long-session/GPU/private-heap budgets and strict population performance remain unresolved. Existing PERF-01–03/PERF-2B and geographic/vertical/water/territory/migration/lighting/no-fit dependencies are preserved. NPCS_ENABLED=false and VEHICLES_ENABLED=false remain unchanged. No Stage 3 or third actor is approved.
