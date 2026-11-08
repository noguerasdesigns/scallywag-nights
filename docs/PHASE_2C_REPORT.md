# Phase 2C — Architectural Validation and Expansion Readiness

Date: November 8, 2026. Inspection checkpoint **`d2c17de`**; unchanged pilot runtime **`ddf0e81`**; protected pre-pilot baseline **`4dc3b90`**. Authority: [ROADMAP](ROADMAP.md), [Phase 2A](PHASE_2A_ARCHITECTURE_AUDIT.md), [Phase 2B](PHASE_2B_REPORT.md), [performance acceptance](PHASE_2B_PERFORMANCE_ACCEPTANCE.md), [open dependencies](OPEN_DEPENDENCIES.md).

**Validation only. No additional architecture or gameplay was implemented.** Recommend that Phase 2 can close **conditionally as the current architecture foundation and inspection baseline**, if the owner explicitly accepts the held issues below. This is not complete visual acceptance, performance acceptance, citywide expansion authorization or permission to begin Phase 3. The roadmap is not silently marked complete by this recommendation.

## Evidence, coverage and limitations

[Gallery](validation/phase-2c/gallery.html), [raw normal-gameplay views](validation/phase-2c/views.json), [inspection jobs](validation/phase-2c/jobs.json), [source preservation/no-fit checks](validation/phase-2c/source-validation.json), [reproduction notes](validation/phase-2c/README.md), [machine-checked result](validation/phase-2c/validation-summary.json). There are **35 captured normal-gameplay views**, one held viewpoint, and eight additional reload/rollback captures: **43 unretouched screenshots**. This is representative review, not certification of every facade or entrance.

The same hash-verified production document runs in a memory-only save namespace. Each captured view advances 50 normal gameplay frames with real player physics, first-person camera, door/room streaming and actual 13:00 or 22:00 clear environment, then freezes the settled frame. Game viewport 1280×720, DPR1, full effect scale1; browser captures 1280×900 including controls. The prior QA-only adaptation suppression holds matched quality; production settings, lighting, controls and materials are unchanged. No collision is removed to obtain a view. Zero persistent writes are forwarded. The latest inspected document's captured console error list was empty; this is not a claim of exhaustive historical console coverage.

Existing Phase 2A inventory buckets use merchandising hints, not approved neighborhood boundaries. This inspection retains that provenance. Two initial broad “Little Havana” bucket views (`w640368238:0`, `w637613673:0`) show SW 25th/23rd Road context and are **supplementary southwest-city samples**, not proof of Little Havana administrative membership. Additional `w294616002:0` and `w294615938:0` inspect the SW 7th Street/SW 10th–8th Avenue Calle Ocho-adjacent context. Overtown review includes NW 5th Avenue/NW 9th Street and NW 1st Street/NW 7th Avenue; the North Miami Avenue/NE 13th Street sample is retained as edge-context, not a new boundary decision. TERR-01 and GEO-01 remain open.

## Architectural validation by area

### Brickell

Pilot IDs **`w436125650:0`** and **`w255188232:0`** retain their commercial/residential identities, original upper facades and ground-floor separation; [day commercial](validation/phase-2c/view-00.jpg), [night commercial](validation/phase-2c/view-21.jpg), [residential alley](validation/phase-2c/view-01.jpg), [night alley](validation/phase-2c/view-22.jpg). Original rendered heights/base heights remain 13.9/4.115 m and 6/2.97 m. The residential alley is narrow; a clear oblique standing position is used, not a view from inside the neighboring building. Existing opaque side panels remain opaque. Both entries pass actual-player opening/entry/exit/reclosure.

Existing jewelry **`w435566455:0`** and boutique **`w300462441:0`** preserve their distinct fixture plans, business names and door styles; [jewelry](validation/phase-2c/view-04.jpg), [boutique](validation/phase-2c/view-05.jpg). They remain functioning shops, not residential lobby conversions. Their sign readability is defective as described in C2-01. Two nearby `skyline:29` reuse instances are reviewed below. No upper-window-to-pavement defect is established in these samples.

### Downtown

Pilot IDs **`w1179066271:0`** and **`w435374802:0`** retain commercial/residential use and original rendered/base heights 6/5.025 m and 10.1/2.97 m; [commercial](validation/phase-2c/view-02.jpg), [residential](validation/phase-2c/view-03.jpg), [night commercial](validation/phase-2c/view-23.jpg), [night residential](validation/phase-2c/view-24.jpg). The unusually large commercial base and shallow upper cap remain a known proportion review; the cached retail use permits a double-height reading but is not a surveyed storey count. No room, opening or ceiling was changed. Both entries pass the player exercise.

Electronics **`w467880487:0`** and robotics **`w300232869:0`** retain their category-specific display arrangements and segmented doors; [electronics](validation/phase-2c/view-06.jpg), [robotics](validation/phase-2c/view-07.jpg). They pass entry/exit/reclosure. Their signs have the same confirmed readability problem as the Brickell shops. A local pair of `skyline:29` reuse instances has repetitive opaque base panels; one view is partly occluded and is not certified as a complete frontage review.

### PortMiami

Actual Port land-mask samples **`w480955437:0`** and **`w464464152:0`** show a residential-looking “RESIDENT ENTRY” versus an industrial “SERVICE LOBBY”; [resident-style sample](validation/phase-2c/view-08.jpg), [service sample](validation/phase-2c/view-09.jpg). Ground floors and upper patterns are separate. The resident sign is a confirmed rendered classification/identity concern within the police-controlled Port, **not evidence that the building is a residence or that a police facility has changed occupants**. It is not one of the four assigned facility lots. Role bindings are separately recorded below. Industrial opaque door leaves are intentional existing material/door choices, not a missing-window defect.

### Little Havana / Calle Ocho context

**`w294616002:0`** and **`w294615938:0`** have distinct bases, upper window fields, readable existing resident signs and visible furnished rooms behind fitted frontage glass; [SW 7th/SW 10th Avenue context](validation/phase-2c/view-34.jpg), [SW 7th/SW 8th Avenue context](validation/phase-2c/view-35.jpg). They repeat the same entry family but show no newly established opening misalignment. Bright floor patches and generic identity are observations, not permission to reclassify occupants or restyle the neighborhood. Actual player traversal was not run through these two rooms; sampled normal support/collision and source tests do not replace all-size entry certification.

### Overtown and northern context

**`w435541338:0`** at NW 5th Avenue/NW 9th Street and **`w436033728:0`** at NW 1st Street/NW 7th Avenue have legible resident entrances, separate upper facades and opaque side panels; [first sample](validation/phase-2c/view-13.jpg), [second sample](validation/phase-2c/view-29.jpg). Supplementary northern sample `w352674170:0` retains the same family. Held thin-footprint **`w352674178:0`** remains a solid base without a new fitted room; [held-base context](validation/phase-2c/view-14.jpg) includes a neighboring working shop, which must not be mistaken for an entrance into the held structure. No population, ownership or territory change follows from these views.

## Findings: defects versus preferences and risks

### C2-01 — Confirmed business sign occlusion — high priority before a business-variation batch

Affected IDs: **`w435566455:0`, `w300462441:0`, `w467880487:0`, `w300232869:0`**. Horizontal architectural trim visibly crosses the business-name lettering in normal day and night captures: views 04–07 and 25–28. This is a readability defect, not a subjective request for a different font or business identity. It is outside the four facade pilot IDs and is not introduced by that pilot.

Source support: [walk-in store installer](../tools/walkin-stores.js) creates a label centered at Y3.62, height0.72 (Y3.26–3.98), while the existing layout-version-2 trim runs at Y3.46 with depth extending forward of the sign plane; some variants also have a Y3.8 canopy. The screenshot establishes overlap; that source relationship is a credible contributor, not a separately measured ray-by-ray diagnosis of every pixel. Doors and fixture plans remain functional. Future work should propose a small **per-building-ID sign/trim layering correction**, with original labels, door clearances and shared assets explicitly protected. No correction or business expansion is included here.

### C2-02 — Confirmed bright-surface legibility limitation; correction unapproved

White/low-detail room-wall or floor regions occur during actual gameplay, including `w436125650:0`, `w1179066271:0`, Port `w464464152:0` and the southwest supplementary samples. Day/night pilot views show the issue without the paused-environment limitation of Phase 2A. The apparent loss of surface detail is confirmed; classifying it as an exposure bug versus an intended high-contrast aesthetic requires an approved visual standard and more isolated diagnosis. It predates/persists independently of the passive decorations; rollback preserves the same rooms/materials.

Do not lower global lighting/bloom, recolor shared materials or change room lights to hide it. Any future interior/lighting proposal requires separately approved scope. This is not evidence of an absent floor or collision gap.

### C2-03 — Confirmed Port signage/binding discrepancy; behavior unverified

`w480955437:0` renders “RESIDENT ENTRY” inside the Port inspection mask. The three density-rendered facility buildings show generic “SERVICE LOBBY” signs, not their agency names. Runtime facility registry identities remain correct, but object metadata is attached only to `PortLot_*` clones; the three mapped facilities have no such clone object. See exact bindings below. This is a source-confirmed presentation/metadata integration gap, **not a demonstrated police/security failure**. Any future per-ID service signage must preserve registry roles, access and behavior.

### C2-04 — Specific local repetition — subjective appearance priority only

`skyline:29` instances **`brickell-lot:w435234025`** and **`brickell-lot:w300753074`**, approximately 77 m apart, repeat the same dark framed opaque panel rhythm; [first](validation/phase-2c/view-15.jpg), [second](validation/phase-2c/view-16.jpg). Downtown **`brickell-lot:w467880493`** and **`brickell-lot:w467880481`**, approximately 89 m apart, repeat that composition; [partly occluded first](validation/phase-2c/view-17.jpg), [second](validation/phase-2c/view-18.jpg). These are the specific low-priority cases where the repeated blank base feels distracting in the sampled street-level views. That judgment is subjective, not a geometric or functional defect. They were photographed separately; no single unobstructed frame certifies both members of a pair.

No blanket skyline fix is justified. `skyline:57` instance `brickell-lot:w708556099` has the same base vocabulary but a different upper pattern; no separate distracting-repetition defect is established from its single view. `skyline:12` instance **`brickell-lot:w954745215`** is **HELD** because no reliable standing candidate passed the source-footprint test for the selected frontage. No screenshot was fabricated and this does not prove the building is globally inaccessible. Future proposals must name individual instance IDs and preserve their template materials, silhouette and collision.

## Four-building pilot regressions and reusable features

[Actual-player tests](validation/phase-2c/doors.json): **8/8 pass** at normal size (four pilots plus four shops), including closed blocking, automatic opening, actual walking entry/exit, leaving the hold zone and automatic reclosure; zero unsupported/headroom samples. Phase 2B's earlier minimum/maximum pilot evidence remains historical; this phase did not repeat every size or city entrance.

[Two non-timed streaming cycles](validation/phase-2c/lifecycle.json): all four rooms are present near their frontages, absent at the distant stop, and restored on return. The four decoration owners remain attached, duplicate count0, owned buffers2,288 bytes and owned textures4. Original entry/door specifications, room/collider/furniture signatures, original material properties and mapped geometry signatures remain identical at each return. The reused viewer's raw outer `stage` label says `performance`; the invoked function is **`__phase2c.lifecycle`**, which collects no frame-time benchmark or loading budget and does not call the prior performance traversal.

[Fresh-document reload](validation/phase-2c/reload-views.json): 4/4 normal views retain the same protected signatures and four stable decoration owners. [Fresh-document URL rollback](validation/phase-2c/rollback-views.json): 4/4 views retain original rooms/materials/geometry/collisions with zero decoration owners, textures or owned buffers. Save-isolated reload is not a certification of every persistent user-save variant. Legacy grid and independent `surfaceCache=off` rollback remain available and unchanged; this phase did not repeat the held cache-disabled timing benchmark.

Safe **existing** per-ID vocabulary, not expansion approval:

- `w436125650:0`: entrance fillets, stepped lintel and source-backed address plaque.
- `w255188232:0`: opaque sill ribs, outer uprights and resident plaque.
- `w1179066271:0`: opaque header fins, retail datum and commercial plaque, inside its unusually tall existing base.
- `w435374802:0`: paired piers, inset sill panels and resident-entry plaque.

[Installer/plan/ownership](../tools/ground-floors.js): one ID-owned root under the retained mapped-cell parent; box geometry and trim/accent materials are shared **by reference** and never edited/disposed by the owner; instance buffers and each label's plane/material/CanvasTexture are owner-exclusive. Repeated queue calls deduplicate. Owner teardown must never dispose shared architecture or room resources. This four-owner bounded registry is not a general city eviction design.

The current pilot stays within its existing frontage depth, below the base boundary and outside the unchanged door/jamb envelope. It adds no collider or transparent opening. The source ownership test checks geometry bounds and shared-reference preservation; actual movement checks retain collision. **Do not copy the offsets onto an arbitrary business or irregular/no-fit building.** Future IDs need their own verified frontage, sign/door/room boundaries, local decorative extent, explicit owner registry, rollback and resource/performance acceptance. Generic storefront trim can overlap signs (C2-01), so family similarity alone is not fit evidence.

## PortMiami exact identity review

Runtime `installPortPoliceHQ` resolves these existing lots; no names, facilities, occupants or security policies were changed:

- **PortMiami Police Command — lot `w828518190`, mapped part `w828518190:0`**: [normal view](validation/phase-2c/view-30.jpg), existing industrial service lobby; registry role present, `PortLot_*` clone metadata absent because density architecture owns the lot.
- **Allied Agency Headquarters — lot `w435386395`, mapped part `w435386395:0`**: [normal view](validation/phase-2c/view-31.jpg), existing industrial service lobby; same mapped-versus-clone metadata distinction.
- **Mech Factory — lot `w828518186`, actual clone `PortLot_w828518186`**: [normal lot-edge view](validation/phase-2c/view-32.jpg), existing authored cyberpunk architecture; clone metadata explicitly names Mech Factory, Cyber Police and existing allies. No density part `w828518186:0` exists: that suffix is only the inspection job key, **not a fabricated mapped building identity**. The image is a lot-edge oblique, not an exhaustive facade/interior review.
- **Police Drone & Air Unit Staging — lot `w435809479`, mapped part `w435809479:0`**: [normal view](validation/phase-2c/view-33.jpg), existing industrial service lobby; registry role present, clone-specific metadata absent.

[Raw facility registry and attachment observations](validation/phase-2c/views.json), [protected source](../tools/port-police-hq.js). The registry's working facility positions/names and respawn/allies remain authoritative for existing behavior. Architectural category hints are not occupant assignments. No field-security test, police dispatch exercise, unit activation, access permission or civilian retail conversion occurred.

## Business expansion candidates — review only

All four previously named candidates remain unchanged and pass the actual-player exercise. They are visually distinct from plain residential lobbies through named signs and category-specific existing furniture, although exterior framing repeats and the sign occlusion reduces legibility.

- **`w435566455:0`**, `city-business-w435566455-0`: Nova Current Jewelry Store 212, `jewelry-one-sided`, security door; existing jewel cases/plinth/security cabinet. A future display/sign frame must first resolve C2-01, not add a new service or transparent room.
- **`w300462441:0`**, `city-business-w300462441-0`: Neon Horizon Clothing Boutique 113, `boutique-gallery`, slide door; mannequin, clothing rack and fitting-room vocabulary. Review the existing canopy/sign layering, preserving business and entrance.
- **`w467880487:0`**, `city-business-w467880487-0`: Cobalt Signal Electronics Store 020, `electronics-perimeter`, segmented door; demo/screen/repair-desk vocabulary. External display rhythm is a possible later per-ID proposal, not a new interaction.
- **`w300232869:0`**, `city-business-w300232869-0`: Nova Arc Robotics Store 210, `robotics-one-sided`, segmented door; robot display, parts shelf and hologram vocabulary. Preserve room, door and service identity.

No candidate is approved for implementation by this review. Resolve ownership of any existing per-store sign/trim before changing it; passive additions cannot silently take ownership of original meshes or shared materials. Do not expand into PortMiami businesses.

## No-fit holds and protected assets

All **580 original review IDs** exactly match Phase 2A's classified set. Every one still has no new fitted lobby or preserved-business assignment: 86 short-frontage, 283 road-distance, 99 thin/shallow-envelope, 112 irregular-containment/sampling holds. These are fitter diagnostics, not proof that a safe alternate room exists. The live manifest and source data remain unchanged. The source-lot `w435882523` fit warning remains GEO-02; no building was forced into it.

Preserved: all existing footprint/heights/upper UV/material geometry, 35 original interactive assemblies, 71 skyline source assets, 105 reused placements, 388 business records, 3,589 fitted lobby specifications, source categories and furniture/doors, Scallywag Towers and secret Skydeck, models/creator data, water/shorelines/roads, surface cache/collision indexes, police/helicopter systems, factions/combat/missions and runtime flags. Counts are the retained source inventory, not a new claim of full rendered acceptance. No new room, transparency, building, NPC or vehicle was added.

## Regression results and dependencies

- **23/23 geographic checks PASS**, including protected HTML/geodata/model/creator before/after hash preservation: [log](validation/phase-2c/geographic-tests.txt).
- **7/7 focused checks PASS**: architecture library, ground floors, store collision, walk-in stores, facade apertures/door styles, pilot ownership/preservation and geographic surface cache: [log](validation/phase-2c/architecture-tests.txt).
- [Read-only browser evidence validator](validation/phase-2c/validate_evidence.py) passes source/quality/save-isolation, eight player cases, two lifecycle cycles and exact original geometry/material/room/collision signatures through reload/rollback. Runtime `index.html` SHA256 remains `5251f96bef52903e4b4894656fe6c853bb79066038e3ae2f969e41e47a133a41`; production source/data/assets diff against `ddf0e81` is empty.

**Performance remains HELD.** The [nine-run investigation](PHASE_2B_PERFORMANCE_ACCEPTANCE.md) did not establish a reproducible facade-specific cause, but the strict 5% guard failed an on/off target pair (+5.36%) and another longer warm pair (+89.47%). Neither result is waived here. No benchmark was repeated and no renderer/cache adjustment was made. A new read-only GPU/compositor/GC/context-lifetime diagnostic hypothesis is required before further performance experimentation. PERF-01–03 and QA-01 remain open.

Carry forward C2-01 sign layering and C2-03 service identity presentation as specific, separately approved architectural candidates; C2-02 bright-surface diagnosis and C2-04 local repetition as qualified reviews; GEO-01/02 and TERR-01 for provenance/fit/boundaries; INT-01 and NAV-02 for room/entry/vertical/all-size integration. Existing access, vertical/water datum, migration, police/aerial and persistence dependencies remain exactly as registered in OPEN_DEPENDENCIES; this report closes none of them.

## Conditional close recommendation

**Yes, conditional closure is reasonable for the existing Phase 2 architecture foundation and this bounded inspection/refinement scope**, provided the owner accepts the documented visual defects, held fits/views, coverage limits and performance hold as explicit follow-up dependencies. It is not reasonable to declare citywide architecture finished or the passive approach ready for unrestricted rollout. The four-building approach is functionally stable within its validated ownership and collision bounds; its broader performance acceptance and fit on additional identities remain unapproved.

Before any future batch: name exact IDs, verify original signs/frontage/door/room and use, approve passive designs and ownership, preserve the protected baseline, and validate normal gameplay/stream/reload/rollback plus the relevant performance gate. Phase 3, Port changes, skyline/business expansion and citywide rollout require separate authorization. ROADMAP.md and OPEN_DEPENDENCIES.md remain unchanged pending the owner's closeout decision.
