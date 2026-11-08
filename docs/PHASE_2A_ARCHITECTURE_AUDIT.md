# Phase 2A — Architecture Inspection and Visual Standards

Date: November 8, 2026. Documentation/inspection baseline: `bc02199`. Protected runtime/data/assets: **`4dc3b90f75b0ffa60b7d71e9ef15e84fb598c8ec`**. Authority: [ROADMAP.md](ROADMAP.md), [PHASE_1_CLOSEOUT.md](PHASE_1_CLOSEOUT.md), [OPEN_DEPENDENCIES.md](OPEN_DEPENDENCIES.md), [DEVELOPMENT_AUDIT.md](DEVELOPMENT_AUDIT.md).

**Inspection and plan only. No architectural implementation or Phase 2B work.** Production runtime, buildings, materials, source geography, roads, water, models, interactions, flags, saved placements, police and helicopter are unchanged. Existing working bases and storefronts should be refined selectively, not replaced by a new city generator.

## 1. Inventory and geographic confidence

Full identity-level [CSV inventory](validation/phase-2a/architecture-inventory.csv), [summary/provenance](validation/phase-2a/inventory-summary.json), [580-record no-fit review](validation/phase-2a/no-fit-review.json), and [reproducible audit script](validation/phase-2a/build_inventory.py). Run the script from repository root with the existing geographic Python environment; it reads production data and writes only the Phase 2A documentation inventory, never geodata or game assets.

**4,769 inventory rows:** 4,557 footprint-derived mapped buildings, 35 original interactive assemblies, 71 original skyline placements, 105 reused infill placements (69 skyline-source instances and 36 original-building-source instances), and the separately protected Scallywag Towers landmark. Original/infill source reuse is recorded by identity; a cloned original assembly is not automatically a new working business or duplicated door interaction.

For mapped buildings each row records original building/OSM-part ID, source chunk, center, exact cached footprint, rendered height, facade family, category/source, base height, fitted room dimensions or preserved business identity/layout. Original assemblies use rotated authored envelopes, explicitly distinguished from their larger clearance lots/OSM footprints. Tower height/outline are not fabricated: deck reference is 110 m; total rendered height and physical footprint require separate measurement. Its existing site identity is `w995059087`.

**Neighborhood limitation:** no approved administrative neighborhood polygons are present. The CSV reuses the existing merchandising hints in `tools/geo/build_business_catalog.py:area`, with actual membership in `geodata/portmiami/runtime.json:land` taking precedence for the Port inspection mask. These are provisional inventory buckets, not real neighborhood boundaries, faction polygons or ownership assignments. The broad Little Havana/Overtown labels reflect those existing hints and must not be used for geographic decisions. TERR-01 remains open. Rendered heights are existing game values, not surveyed Miami elevations.

### Brickell first-slice bucket

234 mapped buildings, 21 original interactive placements, 27 skyline originals and 63 reused infill instances. Mapped heights 6–180 m. Facades: 54 stucco, 62 aqua, 52 office, 66 glass, using the existing four material families. Ground floors: 169 fitted lobbies, 25 preserved businesses, 40 base-only no-fit records. Category hints: 193 apartment, 18 residential, 12 office, six hotel, five commercial.

Prioritize the verified streetside samples `w436125650:0` (commercial) and `w255188232:0` (apartment), then a selected existing business frontage and the repeated original-source assemblies. Do not expand to all provisional bucket contents in one batch.

### Downtown first-slice bucket

647 mapped buildings, eight original interactive placements, 38 skyline originals and 35 reused infill instances, plus the tower landmark recorded separately. Mapped heights 6–180 m. Facades: 181 stucco, 163 aqua, 162 office, 141 glass. Ground floors: 465 fitted lobbies, 83 preserved businesses, 99 base-only no-fit records. Category hints: 571 apartment, 36 residential, 16 office, seven hotel, 17 commercial.

Prioritize `w1179066271:0` (commercial) and `w435374802:0` (apartment). Scallywag Towers remains a unique protected waterfront landmark regardless of the provisional merchandising label; its site, secret Skydeck, geometry, neon, pool/bar, cast, helicopter and interactions are not improvement candidates.

### PortMiami inspection mask

76 mapped footprint parts, heights 6–34.4 m. Facades: 17 stucco, 22 aqua, 17 office, 20 glass. Ground floors: 58 fitted lobbies, no preserved catalog businesses in this mask, 18 base-only no-fit records. Category hints: 59 industrial, 16 apartment and one residential. These hints are architecture-generator classifications, **not approved occupants or a change to police-controlled identity**.

The separate Port runtime has 92 source lot records: 66 are marked density-owned and skipped by the original-assembly Port clone path. The other 26 are fit-or-review candidates, not 26 certified rendered buildings. Their lot footprints/centers/dimensions and status are retained in the summary; actual clone selection is runtime fit-dependent. The source-lot warning `w435882523` remains held (GEO-02); do not fill it with a distorted model.

`tools/port-police-hq.js:installPortPoliceHQ` selects existing available lots for **PortMiami Police Command, Allied Agency Headquarters, Mech Factory, Police Drone & Air Unit Staging**. Names are metadata attached to existing architecture, not four new architectural models. Preserve their exact selected lot identities/role and all police behavior. Phase 2B Port work, if later approved, should be a separate identity/signage/service-frontage review; do not turn the Port into a civilian shopping district or infer occupant changes from an “apartment” material/category.

### Wider coverage retained, not proposed for expansion

Other provisional buckets contain 2,473 mapped Little Havana records and 1,127 Overtown records. Their no-fit records are classified so all 580 are accounted for; no architectural rollout beyond Brickell/Downtown is proposed here. Port is an inspection/identity-control sample. The inventory is source-complete for the listed assembly families, not exhaustive rendered-vertex or room-by-room certification of the whole city.

## 2. Existing architectural systems to preserve

- Original 35 named/interactive buildings, their material/UV/geometry identities, door pivots, original interiors and rigid geographic transforms; `geodata/brickell/source-inventory.json`, `tools/architecture-library.js` and original runtime assemblies.
- 71 skyline source templates and 105 existing reuse placements; source extraction/UVs, upper silhouettes, neon and instancing in `tools/brickell-world.js`. Never solve repetition by replacing them or globally restyling every shared template.
- All 4,557 mapped footprints/heights and four current upper-facade families in `tools/mapped-buildings.js`. Changes below an approved base boundary must leave upper geometry/UVs intact.
- All 388 existing businesses (15 pilot + 13 rollout + 360 catalog records), their IDs, categories, fixture plans, named signs, door styles, entry dimensions, operational logic and collision. Thirty business categories and 150 existing layout templates are available; variety does not require inventing 150 new interiors.
- 3,589 fitted lobbies, six base categories, source/frontEdge/room containment, furniture/door streaming and original no-fit holds in `tools/ground-floors.js` and `tools/walkin-stores.js`.
- Scallywag Towers and other named landmarks, police-controlled Port roles, hospital and original authored storefronts. Preserve neon/material/lighting quality, imported characters and all lore.
- Phase 1D surface cache, shared template/material/texture ownership, floor/collision indexes and URL rollback. Keep all Phase 1 navigation/access/vertical/territory/migration/performance holds in force.

## 3. Ground-floor/window verification

**Existing safeguards work at source level:** `groundFloorGeometry` splits facade triangles at the base-height plane, interpolates normals/UVs and retains upper material groups; `walkInFacadeGeometry` cuts the existing fitted aperture. `groundFloorDetails` adds structural bands/pilasters and inset side panels starting at Y 0.95 m. Fitted lobby glazing uses a sill of 0.75 m (1.1 m industrial). All 71 skyline templates qualify for the existing base treatment (`upgradeSkylineBase`); none is skipped by its minimum-height guard in current data.

The Brickell/Downtown sample screenshots show distinct bases beneath upper window grids. **No blanket “upper windows reach pavement” failure is established by this audit.** The ground-floor test confirms material/UV clipping behavior; it does not prove every rendered facade, original asset, seam or corner is correct. Phase 2B should test named candidates and preserve this successful separation, rather than re-cutting the entire city.

## 4. Findings and prioritized candidates

Evidence levels: **rendered observation** means visible in the isolated inspection screenshots; **source-confirmed** means established code/data behavior; **review risk** needs a normal-playing-state or additional angle before implementation. Candidate approval is not implied by priority.

### A-01 — Repetitive entry composition and generic identity — P1

**Source-confirmed + sampled rendered observation.** 4,255/4,557 mapped bases use the apartment category; 3,388 of 3,589 new lobbies are apartment lobbies. The apartment interior/base family has only three seeded variants, with common rectangular entry, pilaster/sign strip and generic “RESIDENT ENTRY.” Commercial samples repeat “COMMERCIAL LOBBY.” Category provenance is 903 OSM-derived, 3,595 inferred-existing-style, 59 inferred Port warehouse style; inferred use is not real occupancy evidence.

Named pilot candidates: Brickell `w255188232:0` (6 m building, 2.97 m base, 10.15×10 m lobby) and `w436125650:0` (13.9 m, 4.115 m base, 11.97×10 m lobby); Downtown `w435374802:0` (10.1 m, 2.97 m base, 12.84×10 m lobby) and `w1179066271:0` (6 m, 5.025 m base, 15×8 m lobby). See browser evidence below.

Proposed scope: separately approved passive address/entry-sign framing, recess/trim composition and street-facing decorative variation for these four records, tied to stable IDs and actual available frontage. Preserve door opening, glass leaf, sill, room, name/occupant meaning and interaction. Residential entries must not become shops just to increase variety. Occupancy/classification changes are held.

### A-02 — Opaque side “window” panels — P1 visual review

**Source-confirmed; flat dark side panels visible in sampled streetscapes.** `groundFloorMaterials().window` is a `MeshStandardMaterial` without transparency/transmission (runtime inspection: `transparent:false`, opacity 1). Thus the inset side panels are opaque reflective/infill treatments, not view-through storefront windows. This is distinct from functioning storefront/lobby glass (`storeAssets().glass`: transparent, opacity 0.14, depthWrite false), which should be preserved.

Named review candidates: same four sample records, especially the side panel run beside `w255188232:0`, plus `w435374802:0`. In Phase 2B first compare the existing opaque architectural panel against a clearly intentional opaque display/spandrel treatment using current assets. **Do not globally turn this material transparent:** there may be no room behind it, and transparency would expose missing interiors or adjacent geometry. Genuine new view-through bays require separate contained-room/interior acceptance under INT-01/Phase 3.

### A-03 — Base/lobby proportions on short buildings — P1 review risk

`w1179066271:0` has a 5.025 m base in a 6 m rendered building and 4.905 m lobby ceiling. The very shallow upper cap is visible in its screenshot. The rendered commercial source does not prove a two-storey building; double-height commercial use may be valid. This is a **specific proportion review**, not permission to shrink its working room, move its aperture or invent a storey.

Phase 2B may propose external transom/sign/head framing within the current envelope after reviewing source use and screenshots. Any ceiling, portal or functional room change stays outside the proposed facade-only batch.

### A-04 — Repeated skyline-base palette selection — P2, source-confirmed

`upgradeSkylineBase` chooses `String(id).length % 3`, not a hash of full identity. Current skyline IDs yield two choices: 61 templates in one palette, ten in another; the third is unused. Reuse reinforces this: `skyline:29` appears eight times in infill, `skyline:12` and `skyline:57` five each; original assemblies 23 and 4 each recur six times.

Candidate review: existing `skyline:29`, `skyline:12`, `skyline:57` instance identities from the CSV, then original-source 23/4. Do not globally change original asset materials or template colors. Any later approved variant must be per explicitly selected instance/base decoration, preserve upper parts/neon and avoid altering functioning original storefronts. These templates were not individually photographed in this audit; rendered severity remains to be verified before implementation.

### A-05 — Port category/role mismatch risk — P1 classification review, separate batch

The 16 apartment + one residential ground-floor hints inside the Port land mask may produce inappropriate residential-looking signs relative to its police/allied/service role. Samples include `w480955437:0`; industrial comparison `w464464152:0`. A category hint is not proof that a specific sample is Police Command or Mech Factory, and must not change owner/behavior.

Proposed next step: match actual facility metadata to lot/building/part identity, inspect signage/entry/service hierarchy, then submit a small passive service/agency facade proposal. No retail conversion, restricted-access changes, security/door alterations, police spawn behavior or ownership edits.

### A-06 — High-contrast lobby lighting appearance — P2 review risk

The paused inspection views show bright, low-detail interior/floor regions near repeated light sources, especially the two commercial samples. **This is not a certified production exposure defect.** The inspector requests `setHour(13)` after pausing; the full environmental cycle is not advanced, and the sky remains dark in these captures. It is not a standardized daylight test or a valid basis for changing global lighting, bloom or emissive materials.

Before proposing a correction, reproduce the same named view through normal gameplay at fixed actual day/night/environment states with baseline settings. Keep global lighting/neon/postprocessing untouched. If confirmed, any room/material change requires a separate protected-interior scope; exclude it from initial facade-only Phase 2B work.

### A-07 — Awkward/no-fit entrances and unverified street frontage — P2 hold

All 580 no-fit records intentionally retain a base without a fabricated entrance. Fitted candidate acceptance uses segment midpoints, a 32 m road-distance threshold and a coarse set of widths/depths. A mathematically contained room is not proof of curb access, correct building use, all-size collision or street-facing legibility. No confirmed blocked sample entrance is asserted here: the two earlier lobby probes and current focused ground-floor/store tests pass.

Treat remaining entrances, corner seams and no-fit lots as review holds. Do not “repair” missing doors by opening a solid wall or changing roads. GEO-02, INT-01, NAV-02 and source provenance constrain any later proposal.

## 5. All 580 no-fit records classified

These are **exclusive diagnostic buckets**, applied in the order below to the existing held IDs. They explain failure under the current algorithm, not permanent geometric impossibility or approval for another room. All retain their existing base/no-fabricated-entrance disposition.

- **86 short segmented frontages:** no individual exterior segment reaches the fitter's 6 m minimum. Examples `w435880735:0`, `w435844851:1`, `w643474954:0`. Do not stretch a room or building. Later survey may distinguish truly tiny buildings from collinear segmentation; no polygon simplification was applied.
- **283 sampled road-distance failures:** sufficiently long edges exist, but their sampled outside-midpoints exceed the fitter's 32 m nearest eligible ground-road threshold. Examples `w483446242:0`, `w648134828:0`, `w300463192:0`. This does not prove no physical access: service/courtyard/road metadata or a midpoint heuristic may be the cause. Verify original access/use before changing a frontage decision; never move roads or make up entrances.
- **99 thin/shallow envelopes:** street-distance-eligible segments exist, but the minimum rotated envelope dimension is below 5.2 m. Examples `w352674178:0`, `w435375442:0`, `w637612786:0`. Preserve as non-enterable service/small-structure architecture unless an independently approved suitable design exists; the current 5.2 m-wide, 6 m-deep minimum room is not appropriate.
- **112 irregular containment/sampling failures:** eligible street-edge samples and broader envelopes exist, but the current tested rooms do not fit. Examples `w648161691:0`, `w637613166:0`, `w435388039:0`. Concavity, holes, shallow local depth, orientation and coarse width/depth sampling need individual review. Do not conclude “safe room exists” from envelope area; keep the hold.

Current fitter tests widths `min(15, edgeLength−0.8)`, 8 and 5.2 m, depths 10/8/6 m, a contained polygon with 0.001 m tolerance, and an eligible ground-road sample. The audit reuses those road eligibility/distance conventions without calling the production writer or relaxing a rule. Class precedence matters: short frontage and road distance are tested before envelope thinness. No invalid-room recovery or data regeneration was performed.

Counts by provisional bucket: Brickell **40**, Downtown **99**, Port land mask **18**, Little Havana **313**, Overtown **110**. Every held ID, category, rendered height, source cell, area/envelope/frontage metrics and diagnostic code is retained in the no-fit JSON. This complements, rather than replaces, the authoritative original manifest/review list.

## 6. Storefront variation using existing categories/templates

The current catalog has 30 categories × five layout templates = **150 templates**. Existing businesses already cover convenience, tattoo, restaurant, boutique, barber, electronics, nightclub, gym, boxing, robotics, cafeteria, bar, fast food, cigar, garage, pawn, VR, motorcycle, salon, clinic, laundry, jewelry, bakery, florist, bank, sneaker, pharmacy, gun, liquor and cyberclinic. Preserve their current use/IDs; layout count is not proof of 150 distinct exterior appearances.

Source-backed candidate comparisons for a later **external decoration-only** business batch:

- Brickell `w435566455:0`, store `city-business-w435566455-0`, existing `jewelry-one-sided` layout; compare a restrained original display/sign frame using existing fixture/material vocabulary.
- Brickell `w300462441:0`, store `city-business-w300462441-0`, existing `boutique-gallery`; review canopy/entry-sign proportions and passive display-frame identity.
- Downtown `w467880487:0`, store `city-business-w467880487-0`, existing `electronics-perimeter`; review external display/sign rhythm with existing electronics props.
- Downtown `w300232869:0`, store `city-business-w300232869-0`, existing `robotics-one-sided`; review a distinct external service/display vocabulary using existing robotics assets.

These four business candidates were inventoried from source, **not photographed or declared defective**. First inspect them in normal gameplay. Do not move merchandise/furniture, change layouts, add new business services, alter names/hours/access/door styles, or clone working shops onto no-fit lots. Residential office/hotel entries can vary through passive address bands, frames, material rhythm and existing non-interactive facade vocabulary without commercial reclassification.

Implementation constraint: mapped render geometry is batched by material/cell and lobby geometry has live ownership. A global `groundFloorMaterials`, `groundFloorDetails`, `lobbySignMaterial` or shared-template change could affect thousands of unrelated buildings. Any approved pilot needs a stable, per-ID passive facade scope with explicit ownership; do not rebuild the cell or patch a global material to change four facades. INT-01/PERF-02 remain gates.

## 7. Proposed Phase 2B batches — all await approval

**2B-0: reference/acceptance capture.** The four photographed Brickell/Downtown records above; establish normal-playing-state front, oblique and street-context views at actual day/night settings and record footprint/base/aperture geometry, material IDs and operational door behavior. Resolve the paused-lighting limitation and source use of the 6 m commercial building before assigning fixes. No global style change.

**2B-1: four-record entry identity pilot.** Subject to 2B-0, propose distinct passive external base/sign/recess/trim treatments for `w436125650:0`, `w255188232:0`, `w1179066271:0`, `w435374802:0`. Preserve the existing door leaf/sill/aperture, interior, room height, collisions, upper facade/UVs, material quality and occupancy. Do not make a transparent bay without approved visible geometry behind it. Approval should name the exact records and external elements, with preview images and a small reversible diff.

**2B-2: four existing-business visual comparisons.** Inspect the four jewelry/boutique/electronics/robotics records before choosing any passive exterior variation. Reuse their existing categories/templates and assets; no new room or interaction. Approve this separately after the entry pilot's collision/streaming/quality gate passes.

**2B-3: limited repetition review.** Photograph selected `skyline:29`/`:12`/`:57` and original-source 23/4 reuse instances. Propose per-instance base decoration only where measured repetition is actually distracting. Do not alter original architecture, neon or every shared template; this batch is held until selected instance IDs and ownership are reviewed.

**2B-Port: separate role audit/preview.** Verify facility-to-lot/part mapping and review `w480955437:0` against `w464464152:0`. Propose neutral police/allied/service exterior identity only after actual role resolution; no ownership/access/behavior or shop conversion. Preserve existing Police Command/Mech Factory identities. Keep Port out of the Brickell/Downtown production pilot unless explicitly included in approval.

**No-fit disposition:** retain all 580 holds. Phase 2B may review passive exterior legibility on explicitly selected no-fit structures, but new openings/rooms need a separately approved Phase 3/access/fit scope. No citywide regeneration, footprint stretching or filler storefront rollout.

## 8. Measurable acceptance criteria for Phase 2B

These are **proposed pilot acceptance tests**, not approval of Phase 1 route or performance budgets.

### Visual and identity

1. Fixed 1280×720, DPR 1, existing effect/quality settings. For four pilot records, capture front (~6 m), oblique (~8 m) and street context (~25 m) at actual normal-game day and night states: **24 paired baseline/proposal views**. Record camera pose, environmental state, source hash and stable building ID. Do not use the paused hour-request fixture to pass exposure acceptance.
2. Four pilot treatments must differ in at least two approved passive features (for example sign/frame composition, recess/trim rhythm, existing material accent), while retaining current occupant/use meaning. No requirement to turn every ground floor into retail. Inspect seams, no floating frames, no z-fighting and no view into unmodeled interiors at each angle.
3. Preserve exact original model assets, transforms, footprints, heights and upper silhouettes. Above the approved base boundary, position/normal/UV/index data must remain identical (or explain unavoidable clipped-boundary interpolation and verify within 1e−6); prefer passive additions that do not touch original upper geometry at all. Ground-floor sills/base band must remain visibly distinct from upper windows in every pilot view.
4. Original named landmarks, tower/secret Skydeck, hospital, skyline shapes, neon, police roles and original authored storefront identities remain unchanged. No global lighting/bloom/material/texture-quality adjustment to make the pilot look better.

### Collision and interaction

5. Existing door aperture, pivot/leaf trajectory, trigger/hold timings, style, sill, floor/ceiling, room contents and furniture collisions unchanged. Sweep entry/exit in both directions with actual scale-1 shield (radius 0.6 m, height 1.85 m), then the largest supported intended body envelope. Closed doors must still block; open doors must allow the previously valid path.
6. No new unsupported sample, ceiling contact or displacement >0.03 m along approved prior approach/entry paths at ≤0.15 m sampling. Existing unrelated held paths remain held; do not widen acceptance or remove collision to pass. Test camera rays at front/oblique and within the unchanged vestibule. Decorative additions stay outside the existing clearance envelope and introduce no interaction/collision change.
7. For any no-fit candidate, room count remains unchanged (zero new fitted room) unless a separate fit/interior approval is provided. Footprint containment alone cannot approve access. Preserve NAV-02, ACCESS and vertical/territory holds.

### Streaming and performance

8. Load, leave, return and repeat at least three identical route laps with both the existing cache enabled and `surfaceCache=off`. No missing or duplicate base decorations, signs, floors, stores, textures or colliders; verify stable parent/material/store identities and exact reconstruction of approved visual state.
9. Declare expected added vertices/draw calls/texture bytes per selected pilot before implementation. Reuse shared existing assets safely and keep per-ID decoration bounded. Retained counts after warmed repeated laps must plateau within the declared bounded additions; protect shared resources and live room/collision/helicopter references. Do not expand surface-cache disposal to mapped/interior objects.
10. Use at least 300 warmed frame intervals/stop and three matched runs for performance comparisons. Proposed incremental guard: no >5% p95 frame-time regression beyond run variance; investigate rather than reduce visual quality. Record cold-frame gaps/readiness and GPU/CPU retention. This does not approve the still-unmet 100 ms/1,000 ms Phase 1 targets or certify release GPU stability.

### Asset/data preservation and regression

11. Diff against protected runtime `4dc3b90` and audit checkpoint `bc02199`; only explicitly approved facade/inspection/acceptance files may change. Hash original GLBs/textures and protected upper/model data; exact equality for geography, shorelines, road/water levels, footprint/placement records, character/cast/creator data, flags, police/helicopter/gameplay/interaction modules and browser saves. No broad synchronizer rewrite of unrelated bundled code.
12. All **23 geographic checks** must remain passing plus cache lifecycle, ground-floor, store collision, store-facade and affected architecture tests. Capture actual normal-play door/entry and cache return evidence for the named pilot. Existing unrelated fixture failures are not permission to edit protected systems. Every accepted batch needs an isolated commit, exact file/function list, before/after evidence and a reviewed rollback.

## 9. Verification status, confidence and decision

Fresh focused checks in this audit: `node tools/test-ground-floors.cjs`, `node tools/test-store-collision.cjs`, and geographic-environment `tools/geo/validate_ground_floors.py` all pass: 4,557 unchanged footprint records, 3,589 contained street-facing lobbies, six categories and ten existing pilot identities. Source inspection confirms current clipping/sill safeguards; passing tests do not certify every street view.

The preceding closeout's 23/23 geographic result remains referenced through [its log](validation/phase-1-closeout-regressions.txt). No production code/data was changed in Phase 2A, so this audit does not claim a new full regression or performance traversal. `git diff bc02199 -- index.html realmap.html tools geodata models cc` is empty; the protected game-source SHA256 remains `1845f1d0460f2a9bf21c0a22a0671c6f8c7920c40a09580dbd4aa59cc3a90513`.

The browser inspector is an in-memory copy of that hash-verified game with memory-only localStorage. It uses existing source builders, floors and room/door functions at their authored coordinates; only the inspection player's/camera's temporary position and visibility/time request change. No modified architecture, new asset, changed interaction logic or persistent save write is used to manufacture a finding. Existing production modules are never imported from audit output. HUD/minimap update behavior in the paused fixture is not part of this architecture audit.

The inventory covers source identities, rendered height values, facade families, room configurations and all 580 held fits. Actual rendered review is a small named sample, not all 4,769 rows. No administrative boundaries, use/occupant reassignments, real-world measured heights, all-entrance certification or global visual defect is inferred from it.

**Recommendation:** approve only a narrowly named Phase 2B-0/2B-1 reference-and-passive-entry pilot first, preserving functioning doors/interiors and the existing art direction. All batches above are proposals. Wait for explicit Phase 2B approval; no architectural changes were implemented during Phase 2A.

## 10. Browser evidence index

[Raw seven-record evidence](validation/phase-2a/browser-evidence.json); [save-isolated inspector](validation/phase-2a/viewer.html) and [inspection-only probe](validation/phase-2a/inspect-probe.js). These documentation fixtures are not part of the production game. Seven views were actually inspected; the six room samples reported existing rooms installed, and the held no-fit sample reported no lobby. The recorded console error list is empty. Day/night/exposure limitations above remain applicable to all captures.

- [Brickell commercial — w436125650:0](validation/phase-2a/brickell-commercial.png): distinct base, generic commercial sign, repeated glazed entry composition.
- [Brickell apartment — w255188232:0](validation/phase-2a/brickell-apartment.png): ground-floor band, repeated resident sign, side panel run.
- [Downtown commercial — w1179066271:0](validation/phase-2a/downtown-commercial.png): tall base within a short mapped building; proportion review required, not a certified wrong-storey defect.
- [Downtown apartment — w435374802:0](validation/phase-2a/downtown-apartment.png): same entry/sign family beneath retained upper windows.
- [Port service — w464464152:0](validation/phase-2a/port-service.png): existing service lobby/security treatment to preserve while reviewing passive agency identity.
- [Port resident-label sample — w480955437:0](validation/phase-2a/port-resident-sign.png): actual resident wording inside the Port inspection mask; exact agency/occupancy meaning remains unverified.
- [No-fit thin example — w352674178:0](validation/phase-2a/no-fit-thin.png): base-only facade with no fitted lobby; do not turn its panel rhythm into a new entrance. This wider-context sample illustrates one held geometric class, not a proposed expansion of the first playable slice.
