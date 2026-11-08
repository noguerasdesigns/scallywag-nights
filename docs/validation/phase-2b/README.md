# Phase 2B paired evidence

The inspector runs the normal gameplay/environment/camera/door path in a memory-only save namespace. It freezes a settled normal frame for screenshot capture, holds the existing default full-resolution effect scale for paired measurements, and does not change production quality, models or behavior.

To materialize the ignored, exact pre-pilot game document from repository root:

```sh
git show 9588f65:index.html > docs/validation/phase-2b/.baseline.html
```

Serve the repository root and open `docs/validation/phase-2b/viewer.html?version=before&cache=on`. Load the isolated game, capture 24 views, run actual player door tests and three laps. `cache=off` tests the existing surface-cache rollback in a fresh document. `version=after` loads the current production index. `start=N` resumes a screenshot batch at a known view index. The baseline SHA256 must be `1845f1d0460f2a9bf21c0a22a0671c6f8c7920c40a09580dbd4aa59cc3a90513`.

`viewpoints.json` uses existing cached footprint geometry plus a 0.63m standing margin to reject positions inside neighbouring mapped buildings; actual runtime floor and collision tests still gate every view. The residential alley context is intentional. It is a camera test position, not a changed world/migration anchor. `source-baseline.json` records the four original entries, heights, footprints, original material/source hashes and cached use evidence. Captures retain the unmodified HUD and document their normal environment state.

The source snapshot is generated from Git and intentionally not committed as a duplicate runtime. Do not use the earlier paused Phase 2A captures as day/night acceptance evidence.
