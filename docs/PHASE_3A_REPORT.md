# Phase 3A — Four Existing Interactive Businesses

Date: November 8, 2026. Protected pre-correction runtime **`ddf0e81`**; inspection checkpoint **`d2c17de`**; Phase 2C evidence `ef5db3e`. Phase 2 closeout commit **`15c2c4b`**. Four-sign implementation commit **`fe46cba`**.

## Phase 2 closeout

The owner accepted **ARCHITECTURE FOUNDATION COMPLETE — CONDITIONAL**. ROADMAP.md now records that status; OPEN_DEPENDENCIES.md preserves C2-01–04, the strict Phase 2B performance hold and all existing geography, navigation, access, vertical, territory, migration and 580 no-fit restrictions. This does not accept citywide architecture or performance. Phase 3A applies only to these four existing businesses; it authorizes no new interior system, services, shops or Phase 3B.

## Exact implementation and preservation

Only `tools/walkin-stores.js` and its identical embedded section in `index.html` change production behavior. The new `STORE_SIGN_LAYER_IDS` whitelist contains exactly:

- Brickell **`w435566455:0`** — `city-business-w435566455-0`, Nova Current Jewelry Store 212; `jewelry-one-sided`, security door.
- Brickell **`w300462441:0`** — `city-business-w300462441-0`, Neon Horizon Clothing Boutique 113; `boutique-gallery`, slide door.
- Downtown **`w467880487:0`** — `city-business-w467880487-0`, Cobalt Signal Electronics Store 020; `electronics-perimeter`, segmented door.
- Downtown **`w300232869:0`** — `city-business-w300232869-0`, Nova Arc Robotics Store 210; `robotics-one-sided`, segmented door.

`storeSignFrontZ(spec)` requires both the approved building ID and its exact original store ID, plus the existing layout-version-2 design. It returns a plane depth 25 mm ahead of the deepest original sign-overlapping trim. The installer changes only the **existing label's local Z position**. Jewelry/electronics/robotics change −0.115 → −0.600 m; boutique changes −0.115 → −0.385 m. No trim is removed or moved. The sign plane, text, UV correction, texture/material, dimensions and Y/X position are the originals. The extra stand-off beyond existing canopy/trim is only 25 mm; it removes the crossed lettering and avoids coplanar geometry without a render-order/depth-test override.

All **384 other business records** retain the original sign depth. No footprint, height, upper facade, room, floor, ceiling, door/pivot/trigger/controller, furniture, collider, shared material, light, renderer setting, geography, water, actor/creator, police, helicopter, faction, combat, mission, flag or save behavior changes. The function allocates no scene resource and performs no per-frame update. The four-entry whitelist is fixed JavaScript bookkeeping, not a new streaming/cache registry.

The existing label remains owned by its original store shell. No duplicate sign, replacement texture, geometry, material, draw object, light or collision surface is created. Its original bottom edge remains at world Y3.33 m, above the largest tested collision body (~2.392 m). No new physical object is made walkable or collidable. Existing detail streaming/disposal and cache ownership remain untouched.

## Before/after and test conditions

[Paired gallery](validation/phase-3a/gallery.html), [baseline views](validation/phase-3a/before-views.json), [corrected views](validation/phase-3a/after-views.json), [reproduction notes](validation/phase-3a/README.md). The original document is taken exactly from `ddf0e81`, SHA256 `5251f96bef52903e4b4894656fe6c853bb79066038e3ae2f969e41e47a133a41`. Corrected runtime SHA256 is `9117d17c4089e0196a5fd4f1ef9a696b105f647c2914faab0a26dbed9109087a`. Both are recorded by the browser fixture, not inferred from a screenshot name.

Twenty-four paired views cover four stores × real 13:00/22:00 clear weather × front/oblique/inside views. The isolated inspector advances normal gameplay/player/door/environment frames, then freezes the settled frame for an unmodified browser screenshot. It reuses the Phase 2B/2C fixture, with identical QA-only resolution-adaptation suppression, original default render/shadow pipeline, 1280×720 game viewport, DPR1, effect scale1 and 1280×900 browser captures. No image processing or exposure editing. Memory-only localStorage forwards zero writes; test staging positions never migrate saved placements.

Paired room specs, seeded layouts, shell/furniture colliders, original leaf dimensions/styles, floor/ceiling transforms, material properties, pooled lights and render/environment settings match exactly. Normal street captures show full original lettering instead of horizontal trim crossing the names. Front/oblique comparisons cover day and night; no flickering/coplanar seam is visible in sampled views. This is sampled visual evidence, not an exhaustive all-angle image test.

## Interior lighting investigation — C2-02 remains open

The unchanged default renderer uses exposure1 and toneMapping0. Recorded daylight hemi/sun intensities are1.8/1.9, night0.78/0.45; bloom changes from0.25 to0.42. The two existing pooled interior lights remain intensity1.4, distance18, decay2, with the same positions before/after. Floor materials remain roughness0.7, metalness0.12 and emissive intensity0.13. Jewelry/boutique floor color is0x293139, electronics0x26354b, robotics0x60736e. Their geometry is the same16×18m floor, thickness0.08m; ceiling/room geometry is unchanged.

The robotics floor shows a bright, low-detail daytime patch that is substantially darker at night; jewelry's darker floor remains more legible. Thus the bright appearance is not a new white floor asset, missing floor or consequence of moving the exterior sign. Existing environment illumination, floor-albedo response and postprocessing interact. Default shadow eligibility/room-shadow behavior is a relevant diagnostic candidate: room mesh creation does not enable cast/receive shadows, and the default main renderer enables shadow maps only for the existing `quality=high` mode. A fresh normal-gameplay snapshot confirms `shadowMapEnabled:false`, `sunCastsShadow:true`, `floorReceivesShadow:false`, `ceilingCastsShadow:false`. Consequently, the tested room floor cannot use a ceiling-cast shadow to reject direct sun; this is a source/runtime-supported contributor to daylight reaching apparently enclosed interiors, not a calibrated diagnosis of every bright pixel. No quality flag or shadow setting was changed.

Day/night comparisons and read-only settings narrow the problem but do not isolate a single causal light/shader/pass. No light, material or global postprocessing toggle was altered to force a result. **C2-02 remains OPEN**, and no claim of a calibrated exposure fix or approved global lighting change is made.

## Player interaction and collision results

[Raw 24-case player exercise](validation/phase-3a/after-doors.json): **24/24 PASS**. Each store is tested in first-person and third-person modes at scales `121.92/210 ≈ 0.58057`,1 and `213.36/165 ≈ 1.29309`. Collision radii are approximately0.348/0.600/0.776m; heights1.074/1.850/2.392m. These derive from the existing supported height bases/range; the character creator, recipes, models and saved characters are not edited. This tests collision envelopes, not every imported rig's visual proportions.

Each case uses normal movement keys and the real door controller: starts outside proximity, confirms closed swept blocking, approaches and opens, walks into the room to localZ4m, continues toZ9m through the existing central aisle, exits toZ−6m and waits for automatic closing. All cases record full opening, entry, aisle travel, exit and reclosure, with **zero unsupported-floor and zero headroom samples**. The selected camera mode matches the requested mode. No collider was weakened, wall disabled or entry teleported into a passing result. Initial detached staging is separate from the walked path. Existing store floors, ceilings, side/back walls and solid furniture remain intact; source store/collision tests cover their rotated boundaries and camera rays.

The central aisle is a representative navigation route, not certification that every corner behind furniture is traversable at maximum size. The original security/slide/segmented door styles and category furniture remain authoritative; no new interaction/service behavior is invented. Before-correction size1 store entry already passed Phase 2C. The only runtime change now is the label transform, and preservation tests independently exclude a door/physics/layout change.

## Interior streaming, reload and scoped resource measurements

[Original lifecycle](validation/phase-3a/before-lifecycle.json) and [corrected lifecycle](validation/phase-3a/after-lifecycle.json) each run three laps through the four stores plus a distant existing stop. **All 12 near visits per run restore the same business/layout/collider signatures.** Far stops hide the retained store shell and unload detailed furniture; returning reconstructs its original fixture plan. Store-shell and existing sign/geometry/texture UUIDs remain stable within each session; every store has exactly one sign. No duplicate room shell/sign or missing reconstructed detail was found.

[Fresh reload](validation/phase-3a/reload-views.json) and [URL rollback](validation/phase-3a/rollback-views.json) each include 12 normal views (four stores × front/oblique/inside). Fresh-document UUIDs correctly change, but all protected business/layout/collision/material/door/floor/ceiling properties match. Reload retains one corrected sign; rollback retains one original sign at Z−0.115. Neither changes business identity or saves. This is save-isolated reload evidence, not an assertion that every existing user-save variant has been exhaustively tested.

The new diagnostic question is narrow: **does a translation of an existing sign create extra render resources/submissions or duplicate retained objects?** This is not a repetition of the held Phase 2B Brickell-return benchmark. Each of 12 store visits per run records120 warmed frame intervals and whole-scene resource counts. The comparison has the same source-derived route, viewport/quality/daytime and camera staging; prior history differs: the corrected session also ran the 24 interaction cases. OS/GPU/thermal/GC state is not isolated. Treat timing as observational, not a causal or release acceptance test.

- **All 12 corresponding stops have zero difference in draw calls, triangles and textures.** At the final robotics return both runs report1,737 calls,1,106,677 triangles and308 textures. The sign implementation adds **zero scene geometry, textures, materials, draw objects, lights or colliders**. Existing sign attribute-byte counts and texture dimensions are identical; the only new persistent bookkeeping is a four-entry JavaScript whitelist.
- Whole-scene geometry-buffer deltas vary from−82,788 to+60,000 bytes across matched stops; endpoint322,562,308 →322,622,308. Existing renderer geometry-object counts and program totals also vary; final programs80 →76. Those counts are not newly allocated sign resources, and they do not establish whole-city memory acceptance. No general eviction or cache-ownership change is made.
- Before p50 is approximately16.7ms, p95 range17.5–33.4ms and p99 range33.3–34.2ms. After p50 is16.7–16.8ms, p95 range33.3–33.7ms and p99 range33.5–34.2ms. Some short windows are substantially slower than the original observations; **do not interpret zero added draw resources as proof of a frame-time pass**. The small, single before/after observational experiment cannot attribute those differences to the sign move, driver/context state, streaming or other existing systems.
- Final JS heap estimates are approximately0.953GB before and0.986GB after; no forced GC or GPU byte/timer measurement. A heap delta is not an allocation attribution. Store/sign ownership and zero added scene resources are established; global resource plateau and performance stability remain held.

**No new sign-specific leak, duplication or submission growth was observed. Formal timing/global performance acceptance is not granted.** PERF-2B and PERF-01–03 remain open; the prior strict5% hold is neither rerun nor waived. Any stronger timing attribution requires a new controlled diagnostic, not quality reduction or renderer/cache tuning.

## Regression and preservation evidence

[Geographic log](validation/phase-3a/geographic-tests.txt): **23/23 PASS**, with protected HTML/geodata/model/creator hashes unchanged during validation. [Focused tests](validation/phase-3a/architecture-tests.txt): **8/8 PASS** — ground floors, architecture library, store collision, walk-in stores, facade apertures/door styles, four-building pilot ownership, surface cache and new four-store sign layering. [Evidence validator](validation/phase-3a/validate_evidence.py) checks all24 original-store pairs, collision/camera case metadata, ownership through three laps and fresh reload/rollback.

The new `tools/test-store-sign-layer.cjs` verifies exactly four approved IDs, unchanged positions for384 other stores,25mm trim separation, original dimensions/texture resources, exact original store IDs and URL rollback. Removing only the exact new helper and label-Z expression reconstructs **the complete `ddf0e81` index and walk-in module byte-for-byte**, so all other production runtime stays protected. The historical pilot/surface-cache scope guards recognize this separately approved helper through that shared restoration utility; their existing ownership/cache/collision assertions remain intact. This is not a general exception for store changes.

The first geographic run encountered the old navigation-map harness's “only map changes” assertion against uncommitted HEAD; no navigation logic failed or was changed. After checkpointing the approved sign implementation, all23 checks pass. The independent complete-bundle restoration assertion verifies that the map and every unrelated runtime section still equal `ddf0e81`; no map test was weakened. No assets, geodata, character data, creator or gameplay subsystem was edited.

## Dependency disposition, commits and rollback

- Phase 2 is **ARCHITECTURE FOUNDATION COMPLETE — CONDITIONAL**, recorded in `15c2c4b`.
- **C2-01 is corrected/validated only for the four approved IDs** by `fe46cba` and this evidence. Other storefronts and any future visual variation remain unapproved; citywide signage is not declared accepted.
- **C2-02 remains OPEN** with a stronger read-only diagnosis. **C2-03/C2-04 remain HELD**, with no PortMiami identity/interior or skyline implementation.
- Strict Phase 2B performance acceptance and existing geographic/navigation/access/vertical/migration/no-fit restrictions remain held. All580 no-fit structures retain their original disposition. No Phase 3B or new gameplay system began.

Immediate sign rollback in a fresh game document: `?layout=geographic&storeSignLayer=off`. This restores original sign depths only; it does not reset saves, change rooms or disable the separately protected passive facades/cache. Existing `facadePilot=off`, `surfaceCache=off` and `layout=legacy` options remain independent.

For code rollback, review **`git revert fe46cba`** and rerun the geographic and relevant store/collision tests. Retain the conditional-closeout and historical evidence commits; do not restore the entire index from an older unrelated revision or reset saved data. Reverting the sign implementation returns the documented sign occlusion. The final documentation/evidence commit is separate and recorded in Git history.
