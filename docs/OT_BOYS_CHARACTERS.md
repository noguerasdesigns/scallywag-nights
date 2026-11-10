# OT Boys uploaded characters and skeletons

Implementation commit: `f250856`. Baseline before this work: `7b894ae`. Owner requested four uploaded OT Boys members, editable names, a physically validated Overtown home near Jackson Soul Food, and skeletons compatible with main-character movement.

## Implementation

- `models/source-upload/ot*.glb`: untouched uploaded originals, with SHA-256 provenance in `validation/ot-boys/assets.json`.
- `models/chars/ot*.glb`: individually weighted 25-bone humanoid skins. Both arm and leg chains use the existing Mixamo-compatible retargeter and existing game animations. No new animation library, generic-body replacement, decimation or texture resizing.
- Full original triangle counts: OT Boy 1 720,412; OT Boy 4 714,199; OT Girl 2 745,440; OT Girl 3 714,702. Each retains three 4096 × 4096 maps. Every exported vertex has finite normalized skin weights.
- Runtime IDs `otboy1`, `otboy4`, `otgirl2`, `otgirl3`; default names OT Boy 1, OT Boy 4, OT Girl 2, OT Girl 3. Existing Character screen supports selecting, renaming, saving and Play As. Imported identity is retained through edits. Native heights are 1.78 m for the men and 1.72 m for the women.
- `tools/ot-boys.js`, embedded in `index.html`, adds a bounded four-member local resident lifecycle. One shared existing game frame driver, serial model construction, cancellation, invisible idle warmup, full skinned-vertex exposure bounds, floor/collision guards and cleanup. Imported geometry/textures are shared and never disposed by resident cleanup; only private driver geometry, cloned materials and skeletons are released.
- First-load registration adds the OT Boys group and the four assignments without replacing existing groups or memberships. Subsequent user renames, reassignment, recall and deletion remain authoritative. Existing drag/delete controls recognize the four local actors.
- `config/ot-boys-home.json` records the exact standing positions, source coordinates and world hashes. Four members stand on the validated sidewalk approximately 30 m from the existing Jackson Soul Food anchor, cell `7_-8.json`. This does not approve autonomous walking, new navigation routes or a geographic territory polygon.
- Local residents load only in geographic mode within 75 horizontal metres and 8 vertical metres of their placement. They remain on their standing placements with existing idle behavior. The uploaded models animate normally when controlled through Play As.

## Preservation

`runtime-patches.json` reverses every exact approved HTML edit back to `7b894ae`; the focused test proves all other HTML bytes are unchanged. Geography, architecture, police, helicopter, existing pedestrian pilot code and admission records are untouched. `NPCS_ENABLED=false`, `VEHICLES_ENABLED=false`; D3 remains unregistered. The civilian development pilot still has its existing three-slot cap and default-off activation.

Creator source and its embedded copy have the same OT-girl height baseline change. Placement source and its embedded copy have the same four-resident picking addition. Preservation tests normalize only exact reviewed OT patches; unknown edits still fail. Two existing unit fixtures were repaired to supply their missing imported-identity stub and the pre-existing ThaiKy migration marker; production behavior was not changed for those fixture repairs.

## Validation evidence

- `node tools/characters/ot-boys/test.cjs`: exact unrelated-runtime preservation, original hashes, complete triangle detail, 4K textures, all skin weights, 25 joints, bounded resident identity and additive/repeated membership registration.
- Isolated browser test `tools/characters/ot-boys/qa.html`: all four attach as one skinned uploaded mesh with 25 bones, no missing bones or retargeter warnings. Existing idle, walk, run, jump and return-to-idle clips pass finite sampled skinned-vertex checks.
- Actual player input moved each uploaded main character 1.93–3.45 m while the existing run animation was active. Model identity remained correct. Rename/save/Play As preserved OT Boy 1's imported identity.
- All four residents were simultaneously visible, with four enabled bodies. Complete actual skinned bounds were checked before exposure. Three leave/return cycles produced exactly 0/4 actors, bodies and roots, with no duplicate residents or reported errors.
- Standard and 0.955 m buffered physical sweeps each sampled 135 centres at intervals under 0.15 m: zero unsupported samples, body contacts, headroom violations, step discontinuities or wall correction. Chunk surfaces, floor data and collision indexes were ready. This is standing-placement evidence, not a route-access grant.
- `gameplay.json` and `physical.json` hold the detailed results; `rigged-world.jpg` shows the actual game. Browser storage was replaced with document-local memory for QA; outer persistent storage remained unchanged.
- All 13 focused character/protected-pedestrian checks pass (`character-regressions.log`). Imported Play As, character editor, lighting, cast membership, deletion and placement tests pass. Single-pedestrian, scheduler, two-pedestrian, refinement and Stage 4A tests pass after exact OT normalization.
- Run the 23 geographic checks using the existing geo Python environment. The map test additionally requires a clean committed asset/creator baseline; it intentionally rejects uncommitted asset changes. Final result: **23/23 geographic checks passed**. Detailed output is recorded in `validation/ot-boys/geographic-checks.log` using the approved asset checkpoint `f250856`. The older `4dc3b90` water validator preservation assertion rejects any new model files; it is not a water geometry failure. The explicit current asset baseline avoids changing that validator. A separate Git comparison to `7b894ae` confirms no existing models, map/water rendering or geographic data changed—only the eight new source/rigged model files were added.

## Performance and limits

Observed four-resident QA session at 1048 × 720, DPR 1: frame p50/p95/p99 19.9/25.2/35.3 ms; native render CPU 8.8/11.8/13.7 ms; resident update CPU 0.3/0.4/0.8 ms. Last full frame: 1,000 draw calls and 3,860,812 triangles. These are observations, not a matched baseline comparison or acceptance of outstanding global performance budgets. The existing automatic effect-scale controller ranged from 0.95 to 0.85 during the test; production quality settings were not edited.

The full-resolution assets are expensive: approximately 145 MB of runtime GLBs, in addition to preserved originals. The four source assets are cached once per document and shared across editor/player/resident uses. Renderer geometry count stabilized at 3,591 after geographic streaming; each cleanup removed four private bone textures and all four roots/bodies, and returning restored them. Chromium heap estimates include world streaming and pending GC and are not proof of long-session leak freedom. No citywide population or further optimization is approved by this work.

The rigs provide body motion, not individual finger or facial animation. Extreme creator deformations may be held by the conservative local resident exposure bounds rather than spawning a body outside its validated envelope.

## Reproduction and rollback

Run `python3 tools/characters/ot-boys/serve.py`, then open `/tools/characters/ot-boys/qa.html` on loopback port 8007. The site and gameplay buttons use save-isolated documents and export only bounded QA JSON to the repository evidence directory. The normal game remains available at `/?layout=geographic`.

To regenerate a skin, run Blender in background with `tools/characters/ot-boys/rig.py -- <source GLB> <runtime GLB> --height 1.78` (1.72 for the women), using the installed Blender environment. Keep originals immutable. `integrate.py` reconstructs only this reviewed integration against its pinned baseline; do not run it over unrelated future edits.

Rollback by reverting the OT implementation commit. Do not reset browser saves. The additive group/assignment records may remain stored harmlessly; reverting does not delete existing user data. Original source GLBs remain preserved in Git history.
