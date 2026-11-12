# Miami 2099 city pass: audit and first benchmark

Status: **benchmark for review, off by default.** Nothing in this pass runs unless the URL carries `city=2099`.

| URL | What it shows |
| --- | --- |
| `/` | The game as before. |
| `/?city=2099` | New planting everywhere; building kit on the benchmark block only. |
| `/?city=2099all` | New planting and building kit on all 34 original buildings. |
| `/?layout=geographic&city=2099` | The same pass on real Brickell streets (two original buildings fall inside the benchmark radius). |

The city stays a clear night with dry roads. No weather, character, vehicle, gameplay, collider, footprint, road or navigation data is touched. Source: `tools/miami-2099.js`, inlined between `M2099:BEGIN` and `M2099:END`. Check: `node tools/test-miami-2099.cjs`.

## Audit

- **Renderer:** three.js r128, one HTML file, HDR bloom and a grade pass. Default quality has no live shadows and a three-light budget, so anything new must carry its own baked light.
- **Two worlds share one kit.** The grid city (`/`) and geographic Brickell (`?layout=geographic`) both draw the 35 original buildings from `city.glb` and the street furniture and planting from `street.glb`. Geographic mode re-batches the same meshes onto real streets and refuses to start if a street mesh's vertex count changes, so the old planting is hidden rather than edited.
- **Planting before:** 253 street palms and 12 Skydeck palms, each a cylinder with a dozen flat two-triangle fronds; 268 shrub mounds; 54 raised beds. One species.
- **Buildings before:** stepped boxes with procedural facade materials (the ARCH pass). Roofs carry a stair head and one or two boxes; podium walls are blank above the shopfronts.
- **Geographic Brickell before:** 1,960 to 2,080 draw calls and 330k to 540k triangles at the spawn. Most of what you see is the 4,466 footprint-generated buildings and flat paving, which this pass does not yet touch.
- **Existing tests:** 5 of 45 already fail on `a0e09a8` (`test-bully`, `test-geographic-surface-cache`, `test-navigation-map`, `test-pilot-facades`, `test-store-sign-layer`). They fail identically with this pass applied.

## What the pass adds

**Planting (both worlds, every palm).** Each old trunk is found by splitting the merged mesh into connected pieces, then rebuilt as one of five South Florida species, planted in rows of one species:

- Royal palm: pale columnar trunk with a swollen base, green crownshaft, round crown and a spear leaf.
- Coconut palm: slim ringed trunk that leans and straightens, drooping fronds, a few dead ones, fruit.
- Sabal palm: stocky rough trunk under a dense ball of stiff fronds.
- Foxtail palm: slender trunk, short crownshaft, bushy plumes from two crossed leaf planes.
- Gumbo-limbo: coppery bark, forking limbs and an open canopy of leaf sprays.

Fronds arch along a curve and fold into a shallow V, with leaflets drawn into an alpha-tested atlas. Leaves are double-sided, let light through from their lit side, vary in colour and move in the breeze. Fronds on the facade side stand up instead of passing through the wall; canopies do not grow into it. Street-lamp light and warm in-ground up-lights are baked per vertex. Shrub mounds gain flowering foliage, raised beds gain bird of paradise and an LED reveal under the coping.

**Building kit (benchmark block, or all with `2099all`).** Rooftop plant laid out clear of pools and the plant already modelled: chillers with fan cowls, air handlers, cooling towers, water tanks on legs, vent stacks and ductwork between them; a lattice mast with dishes and obstruction lights on towers of 28 m and up. Up the podium: service risers with brackets and stacked condensers. Along the ledge: fascia signs. Up the tower: animated LED banners. Neon tubes get their saturated colour back.

Everything is merged into a few meshes per 120 m cell and uses two new shader programs.

## Measured cost

Same camera, default quality, counted by the renderer for one frame.

| View (grid city, `2099all`) | Draw calls before | after | Triangles before | after |
| --- | ---: | ---: | ---: | ---: |
| Street | 1,106 | 1,124 | 269,759 | 400,861 |
| Palm close-up | 612 | 620 | 181,505 | 232,173 |
| Corner | 360 | 372 | 227,120 | 298,842 |
| Facade | 347 | 356 | 175,189 | 238,261 |
| Rooftop | 651 | 675 | 363,425 | 501,551 |
| Skydeck | 280 | 289 | 326,153 | 387,231 |
| Aerial | 1,391 | 1,420 | 798,596 | 941,990 |

| View (geographic Brickell, `2099`) | Draw calls before | after | Triangles before | after |
| --- | ---: | ---: | ---: | ---: |
| Eye level | 1,967 | 1,970 | 386,518 | 405,124 |
| Palms | 2,077 | 2,081 | 542,030 | 559,350 |
| Elevated | 1,964 | 1,964 | 387,330 | 396,781 |
| Roof | 2,063 | 2,064 | 330,203 | 344,117 |

Draw calls barely move; triangles rise by 4 to 49 percent depending on how many trees are in view. **Frame rate was not measured.** These captures ran on a software renderer with no GPU, so only counts are reported. Measure on real hardware with `/?profile&city=2099all` before making this the default.

Screenshots: `docs/validation/miami-2099/`.

## Not done yet

- Daylight. The brief asked for sunny skies; the owner then chose to stay at night.
- The 4,466 footprint-generated Brickell buildings, roads, sidewalks, bridges, water, street furniture and the other districts.
- Tree level of detail. Distant palms draw at full detail.
- Rooftop plant has no collision, so a flying player can pass through it.
- The benchmark radius in geographic Brickell holds only buildings 16 and 17, so the building kit is easier to judge on the grid city.
