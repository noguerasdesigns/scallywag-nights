# City Infill Phase 1

The default-off pilot adds **four buildings across four geographic cells**. Brickell gains a condominium and a hotel with a retail podium. Downtown gains a mixed-use office tower and a retail/office mid-rise. PortMiami adds **zero buildings** pending identification of a vacant industrial parcel. Phase 4B NPC development is paused at the existing city playtest baseline, `44fa2b2`.

Open the [geographic infill pilot](http://127.0.0.1:8007/?layout=geographic&infillPilot=on). The [inspection fixture](http://127.0.0.1:8007/tools/city-infill/qa.html) provides matched views, a travel and return check, and frame timing with isolated browser storage.

## Parcel audit

The audit used the repository’s cached OpenStreetMap extract and current geographic projection. The source is a snapshot of mapped conditions. Brownfield polygons identify candidate sites in the game world. Surveyed ownership and present-day development status are outside the evidence available for this pilot.

The scan classified 49 tagged development polygons. Twenty-three fall outside the targeted pilot areas or playable land. Sixteen are construction or greenfield holds, one brownfield is fully reserved by open-space or infrastructure data, five fit a building and remain candidates, and four are selected. Untagged gaps were treated as open space. Existing source footprints were screened independently of the rendered buildings, including footprints the game does not currently render.

The fit removes rendered streets and sidewalks, source road and path corridors, building footprints and conservative collision envelopes, street furniture, mapped open space and infrastructure, river and bay margins, approved pedestrian routes, playtest network edges, NPC staging points, the tower site and shuttle access. A rectangle with an additional one-metre margin must fit within the residual parcel. The screened pad and shuttle corridors are part of the placement exclusions. Waterfront access has a 12 m water margin in addition to the existing paths. The pilot footprints are entirely on land and have zero overlap with the buffered exclusion set or each other.

The cached PortMiami extract identifies operating industrial terminals as relations `18491464`, `18491465` and `18491466`, plus the overall port as relation `2168371`. General industrial use is insufficient to establish vacancy within cargo and security areas. The PortMiami street photograph records the held condition.

## Selected buildings

- **Brickell condominium**, source way `w1198168804` near Southwest 7th Street. Cell `9_-1.json`, 68 m tall, 505.1 m² footprint on a 4,041.3 m² mapped site. The source explicitly describes a proposed residential tower. Existing mapped footprint coverage on the containing block was 14.93%.
- **Brickell hotel and retail podium**, source way `w1363671585` near South Miami Avenue. Cell `10_-2.json`, 44 m tall, 505.1 m² footprint on an 8,706.2 m² mapped site. Existing mapped block coverage was 11.97%. The clearance screen reserves the river margin and nearby access.
- **Downtown mixed-use offices**, source way `w1363671534` near Northwest 1st Street. Cell `9_-5.json`, 53 m tall, 510.1 m² footprint on a 5,032.2 m² mapped site. The candidate center has no closed block match in the current block index, so the audit leaves its block coverage unassigned.
- **Downtown retail and office mid-rise**, source way `w465518924` near Riverfront Alley. Cell `9_-3.json`, 28 m tall, 455.8 m² footprint on a 5,759.1 m² mapped site. The containing block had zero mapped building coverage before the pilot.

The four buildings cover **1,976.2 m²**. The audited site polygons and exact world bounds are in [phase-1.json](../geodata/infill-pilot/phase-1.json).

## Architecture and streaming

The designs vary footprint proportions, podium height, setbacks, stepped crowns, facade palette, illuminated glazing and window spacing. They reuse the mapped city’s facade and roof materials. Podium windows are opaque exterior treatments. Each cell batches structural masses and trim into instances that share one box geometry. Three shared detail materials add no textures. Detail batches are hidden outside the near-cell range.

The pilot attaches its groups after existing geographic cells and mapped colliders are available. It checks for conflicting runtime collision boxes and saved character positions before installation. An occupied player position defers installation. The pilot registers a collision box for each structural mass in the existing `solids` array. This also exposes roof support through the existing ground query. Removal detaches the cell group, disposes its instanced batches and deletes only its own collision boxes by identity. Geometry and materials remain shared across visits.

All 4,557 mapped building identities, 35 original assemblies, 388 walk-in businesses, fitted lobbies, no-fit holds, Scallywag Towers and Skydeck retain their existing source data. The original geography, shoreline, elevations, gameplay and damage rules remain in the baseline runtime. The city-playtest preservation comparison reverses the exact new bundle before verifying that baseline.

## Visual evidence

- Brickell matched aerial views [before](validation/city-infill-phase-1/brickell-aerial-before.jpg) and [after](validation/city-infill-phase-1/brickell-aerial-after.jpg).
- Downtown matched aerial views [before](validation/city-infill-phase-1/downtown-aerial-before.jpg) and [after](validation/city-infill-phase-1/downtown-aerial-after.jpg).
- Street views of the [Brickell condominium](validation/city-infill-phase-1/brickell-street.jpg), [Brickell hotel](validation/city-infill-phase-1/brickell-hotel-street.jpg), [Downtown offices](validation/city-infill-phase-1/downtown-street.jpg), [Downtown mid-rise](validation/city-infill-phase-1/downtown-midrise-street.jpg) and [PortMiami hold](validation/city-infill-phase-1/portmiami-street-hold.jpg).

## Validation and performance

The browser visit between Brickell and PortMiami released three pilot cells and reduced registered pilot collision boxes from ten to zero. Returning rebuilt the same three cells and restored ten boxes. All four cells were also resident during the Downtown mid-rise inspection, with 13 collision boxes and no runtime holds. [Streaming result](validation/city-infill-phase-1/streaming.json)

At each aerial camera the fixture ran three matched on/off pairs, alternating order. Each sample followed 45 warmup frames and measured 120 frame intervals. It used the same browser, scene, clear 15:00 lighting, 1264 × 547 viewport, renderer DPR 1 and effects scale 1. These paused render measurements isolate the visual cost. Active gameplay and cold-stream performance remain unmeasured.

- **Brickell.** Median p50 was 16.7 ms and median p95 was 17.6 ms in both conditions. Full-frame draw calls increased from 1,167 to 1,176 and triangles from 167,848 to 168,952. [Raw samples](validation/city-infill-phase-1/brickell-performance.json)
- **Downtown.** Median p50 was 16.7 ms and median p95 was 17.6 ms in both conditions. One enabled sample reached 18.3 ms p95. Draw calls increased from 758 to 765 and triangles from 139,521 to 140,313. [Raw samples](validation/city-infill-phase-1/downtown-performance.json)

The browser reported 4,928 geometries and 235 textures in each warm sample. Those counts include the retained shared pilot geometry after initial inspection.

The geographic suite passed **23/23**, and the targeted character, collision, police, Skydeck and population suite passed **26/26**. The read-only audit reproduction command verifies the emitted parcel data against the current inputs. [Geographic results](validation/city-infill-phase-1/geographic-regressions.log) and [protected-system results](validation/city-infill-phase-1/protected-regressions.log).

## Changed files and rollback

- `index.html` embeds the pilot at the existing geographic runtime boundary.
- `tools/city-infill/runtime.js` owns instance construction, streaming, collision and cleanup.
- `tools/city-infill/audit.py` reproduces and validates the placement audit.
- `tools/city-infill/integrate.py` embeds the runtime bundle.
- `tools/city-infill/qa.html` runs isolated browser inspection and matched measurement.
- `tools/navigation/pilot-preservation.cjs` verifies and strips the exact pilot bundle for baseline comparisons.
- `geodata/infill-pilot/phase-1.json` holds the candidate audit and pilot placements.
- `docs/CITY_INFILL_PHASE_1_REPORT.md` and the linked files in `docs/validation/city-infill-phase-1/` record the results.

Remove `infillPilot=on` from the URL and reload to roll back the pilot. No browser save migration is needed. Reproduce the audit with `python tools/city-infill/audit.py --check` using the project’s geographic Python environment.

After approval, the five held candidates that passed the placement screen are the next review set. Expansion should review visible fit and active-play cost, and require distinct vacancy evidence for any PortMiami facility.
