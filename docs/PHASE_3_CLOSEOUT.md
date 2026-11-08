# Phase 3 conditional closeout

Status: **INTERACTIVE INTERIOR FOUNDATION COMPLETE — CONDITIONAL**. Owner-authorized November 8, 2026. This closes the scoped foundation, not interior lighting realism, citywide navigation or every interior.

## Protected baseline and preserved functionality

Protected runtime: **fe46cba**. Investigation documentation checkpoint: **201ed78**. `index.html` SHA-256: `9117d17c4089e0196a5fd4f1ef9a696b105f647c2914faab0a26dbed9109087a`. This closeout changes documentation only; production code, geographic data, assets, flags and browser saves remain unchanged.

Preserve all 388 existing business records, 3,589 fitted lobby specifications, original interiors, automatic door controllers, fixtures, collisions and business identities. All 580 no-fit buildings retain their intentional holds. Existing police, helicopter, Skydeck, characters and architecture are protected.

Phase 3A corrected only the original sign depth at `w435566455:0` (jewelry), `w300462441:0` (boutique), `w467880487:0` (electronics) and `w300232869:0` (robotics). It added no sign resources, room geometry, collision or business behavior; the other 384 businesses remain unchanged.

[Phase 3A](PHASE_3A_REPORT.md) and [its player evidence](validation/phase-3a/after-doors.json) record **24/24 actual-player cases**: four stores × first/third person × smallest/standard/largest supported envelopes. Closed-door blocking, approach/opening, entry, aisle navigation, exit and reclosure passed without unsupported-floor/headroom samples. These remain historical evidence associated with `fe46cba`, not newly executed closeout player cases. They certify these cases only.

[Phase 3B](PHASE_3B_REPORT.md) associates 80 controlled lighting views and a fresh normal three-lap streaming inspection with the same unchanged production runtime. Shell/sign identities survive; detail unload/reconstruction and reload retain original rooms and corrected signs without duplicates. [Normal lifecycle evidence](validation/phase-3b/normal-lifecycle.json) and recorded regression logs remain part of this baseline.

## Unresolved limitations

**C2-02 remains OPEN / CORRECTION HELD.** Sunlight reaches floors despite opaque shell blockers because default shadowing does not account for those obstructions. Shadow maps are disabled; floors/ceilings also lack shadow eligibility. Temporary eligibility flags alone do not fix the problem. Hemisphere light contributes too. Shell-ray tests exclude separate doors, furniture and neighboring buildings; they do not certify every frontage path or quantify physical light energy.

Blanket directional-light suppression was tested and **rejected**: it removes valid frontage illumination, darkens other rooms and leaves walls/furniture inconsistently illuminated. No safe local production correction was established. No production lighting change shipped; no lighting rollback is needed. The diagnostic prototype is not an approved future fix.

**Phase 2B performance acceptance is independently OPEN / HELD.** No reproducible facade-specific cause was established, but the strict 5% guard was not passed. Phase 3B timings are observational unchanged-runtime measurements, not approved budgets. PERF-01–03 remain unresolved; do not repeat the held benchmark without a new diagnostic hypothesis.

[OPEN_DEPENDENCIES.md](OPEN_DEPENDENCIES.md) preserves C2-03 service signage, C2-04 skyline repetition, GEO-01/02, INT-01, NAV/access, vertical/water datum, empty territory registration and all migration holds. No unrestricted bridges, Port routes, vertical transfers, off-network entrances or citywide population routes become approved here. No-fit rooms are not missing features to fabricate.

## Validation

Fresh read-only closeout checks pass **23/23 geographic and 8/8 focused tests** and are recorded in [geographic-tests.txt](validation/phase-3-closeout/geographic-tests.txt) and [architecture-tests.txt](validation/phase-3-closeout/architecture-tests.txt): the existing 23 geographic checks and eight focused business/interior/collision/facade/cache/sign checks. These complement, rather than replace, the historical browser/player evidence. They do not certify all interiors, GPU budgets, long-distance navigation or held routes. No new browser lighting experiment or performance benchmark is claimed.

Reproduce from the repository root:

```sh
python3 tools/run-geographic-checks.py --baseline-ref 4dc3b90
node tools/test-walkin-stores.cjs
node tools/test-architecture-library.cjs
node tools/test-store-collision.cjs
node tools/test-ground-floors.cjs
node tools/test-store-facade.cjs
node tools/test-pilot-facades.cjs
node tools/test-geographic-surface-cache.cjs
node tools/test-store-sign-layer.cjs
```

The geographic Python checks require the existing geographic Python dependencies (the recorded run uses `../work/geo-env/bin/python`). No source regeneration is needed.

## Development and rollback controls

Serve the repository locally, then use `http://127.0.0.1:8000/?layout=geographic` (substitute the actual server port). `/` or `?layout=legacy` preserves the legacy grid. Geographic-only comparison controls are independent:

- `&storeSignLayer=off`: original four sign depths, restoring the known overlap for comparison.
- `&facadePilot=off`: original four-building passive facade appearance.
- `&surfaceCache=off`: Phase 1D surface-cache release/yield/prefetch rollback.

Use fresh documents for comparisons. These controls do not clear saves and must not be made global default changes. A reviewed `git revert fe46cba` would remove the sign correction and restore known occlusion; it is not necessary for this documentation closeout. Revert this closeout's documentation commit alone to undo its administrative changes; its commit is recorded in Git history.

## Phase 4 prerequisites and decision

[PHASE_4A_PLAN.md](PHASE_4A_PLAN.md) proposes **at most four temporary NPCs, two per area**, with no live implementation. Approval must precede its staged work. Local spawn pockets, source-backed pedestrian segments, access, body clearance/support, chunk availability and bounded cost must be verified before a slot can activate. No approved local route is inferred from storefront entry evidence.

Preserve existing pedestrian/vehicle distinctions, assets/animations, stores, police, factions, helicopter and saves. Keep citywide `NPCS_ENABLED` and `VEHICLES_ENABLED` disabled and never activate legacy grid walkers in geographic mode. Phase 4A can proceed only as a separately approved controlled pilot; current approval covers its plan, not NPC activation.
