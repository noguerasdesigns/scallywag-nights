# Geographic city playtest

Launch `http://127.0.0.1:8007/?layout=geographic&cityPlaytest=on`, or use **Menu → Options → City playtest**. **Exit city playtest** removes the opt-in setting. The legacy grid and regular geographic mode remain available. This playtest does not turn on the old `NPCS_ENABLED` or `VEHICLES_ENABLED` populations.

## Skydeck and controls

Bully, Blondie and Coco lacked skins. The playtest uses new 25-bone copies in `models/animated-skydeck/`, retaining original source files, triangle counts, textures and existing animation assets. Other Skydeck characters already had skins. They use the same retargeted locomotion as the player. Activities cycle between walking, dancing, pool approach, swimming in reserved lanes and leaving the pool. Collision uses the existing rooftop floor, furniture and wall geometry. BobbyBeyond remains at his private underground post. Existing character deletion, saved placement anchors, the helicopter and Skydeck protection are preserved.

A visible in-play button switches first- and third-person cameras. Keys **1** and **3** also work. Existing pointer lock, camera collision, sensitivity and saved view preference are reused.

## Crews, boundaries and movement

All configured gangs with assigned members are eligible; empty gangs are not populated with replacement people. Actors stream near the player rather than rendering the whole city at once (10 total, 3 per faction, one pending load). The geographically staged test patrols replace the static uploaded home populations while this mode is active. The original placements remain on disk. Rosters, deletions and edited classes remain authoritative. Missing classes receive stable pseudo-random defaults drawn from the existing seven classes, editable through **Characters → Body → Class**. Existing classes take precedence. Dex remains a crewless Rogue. Red Notice remains covert. Outlanders have no exclusive turf and use local waterfront patrols.

The owner authorized use of the uploaded territory drawing. Its six colored rings are registered in `config/playtest-territories.json` using the same projected meter axes as the world. The original raster, hash, traced pixel coordinates and registration parameters are retained. A sampled fit to the existing land/water rendering aligned 11,027 color samples; this is not a surveyed boundary or a promise of subpixel accuracy. Small overlaps are neutral rather than resolved in favor of either crew. The map's Territories toggle displays these registered boundaries in playtest mode. Old text underneath the colored strokes is not used as ownership. The existing OT Boys standing home lies inside the drawing's Dogs area; test patrols use the drawn OT area while the original home file remains untouched.

The pedestrian graph comes from existing cached OSM node IDs, tags and segment indices, projected in the destination CRS. It is separate from vehicle/police routing. It excludes tunnels, grade-separated segments, tagged crossings and restricted/conditional pedestrian access. Ordinary public roads and pedestrian ways without explicit foot access can be considered in this owner-authorized test mode; all original tags remain unchanged. Continuous terrain, collider and dynamic clearance checks are required at runtime. Actors stop or replan when blocked, with no forced crossings, teleports or invented graph connectors.

Each departure chooses a 50/50 **stay in this area / attempt an excursion** intent. An excursion still needs a reachable source path, streamed ground and physical clearance, so the realized crossing rate is not guaranteed to be 50%. When an enemy enters an owned area and a rival is close enough to see them, the rival challenges and attacks. Protected allies, neutral Outlanders, covert Red Notice and Rogues are not automatically treated as enemies. Player inputs are never taken over.

## Police

Existing surveillance witnesses report crimes. A witnessed gang confrontation can dispatch cyborgs, a Mech and drones from the existing finite PortMiami fleet. Ordinary crimes retain severity-based response. Drones patrol registered districts and can be reassigned to a report. The aerial adapter checks the existing obstacle index, climbs for clearance and holds if it cannot move safely. Cyborgs reuse their ground navigation and twice-speed behavior. Mechs retain indestructibility and Scallywag protection. Police state uses a separate playtest save key; it does not replace normal police state.

## Reproduce

Run `node tools/city-playtest/test.cjs`. The save-isolated browser fixture runs with `python3 tools/city-playtest/serve.py` at `http://127.0.0.1:8013/tools/city-playtest/qa.html`. It uses in-memory storage and writes only named validation evidence. Asset rigging and geographic data generation tools are in `tools/city-playtest/`; raw data and original uploads remain untouched. The integration journal reverses only the reviewed changes to the prior runtime `91d2acc`.

## Verified build and remaining limits

Implementation `5c597c8`; pool-exit refinement and verified runtime `a2913f2`. The final three browser evidence files match the exact committed HTML hash and report unchanged outer browser storage. The existing localhost playtest was opened at the Skydeck.

- **Skydeck:** All 30 actors used skinned rigs. The accelerated 600-second full-cast route test recorded 24 complete walking/dancing/swimming/exit cycles. Six did not complete every stage in that run; crowd congestion remains possible, and the controller holds or replans rather than moving actors through one another or furniture. The new Bully, Blondie and Coco files each retain three 4096×4096 textures, all source triangles, and the original upload alongside the 25-bone copy.
- **Street:** Six Dogs and Dragons were active together near Northeast 2nd Avenue. The observed cross-boundary source segment was OSM way `49236327`, segment 4, original nodes `7706462943` and `6707451472`. The fixture streamed the area and checked support and clearance at ≤0.15 m intervals before playing. Natural patrols, home/excursion intents, rival confrontations and assault reports occurred without scripted crime injection. Other assigned groups remain eligible; this is not a citywide route-coverage acceptance.
- **Police:** Drone `police:drone:1` witnessed a real gang confrontation. The command assigned two drones, four cyborgs and one Mech to the recorded suspect. Over the following eight simulation seconds, the drones advanced about 112 m each, cyborgs 65 m each, and the Mech 96 m, with no recorded blocked reason for those units. The run verifies detection, dispatch and travel, not end-to-end arrival from every district or every crime type. Existing force, immunity and witness rules remain in use.
- **Editor and camera:** The in-play button switched both ways. In the save-isolated creator, Dog 1's generated Necro class was edited to Healer and Save displayed “Saved Dog 1 throughout the city.” The screenshot records the isolated change, not a change to the player's existing save.
- **Performance:** The 360-frame street sample with six active patrols measured 15.5/27.4/46.1 ms p50/p95/p99. This is one local observation, not a 60 FPS guarantee or a matched scalability benchmark.
- **Regression:** 26/26 targeted tests and 23/23 geographic checks passed against `a2913f2`. The original protected HTML reverses byte for byte to `91d2acc` using the exact playtest journal. The pre-existing Port HQ test fixture was supplied its missing legacy layout stub, and the imported-character fixture explicitly tests standard mode.

Evidence: `docs/validation/city-playtest/`. To roll back code, revert the evidence commit, then `a2913f2` and `5c597c8` in reverse order. For normal play, use Exit city playtest; no save reset is needed.
