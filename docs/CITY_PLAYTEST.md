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
