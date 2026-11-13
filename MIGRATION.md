# Scallywag Nights → Unity 6 migration checklist

Source: `noguerasdesigns/scallywag-nights`, branch `miami-2099-city-pass` at commit `e4e8e30`. That is the latest
state, and it includes the city pass, traffic, pedestrians, Port HQ, Uzer, the Mixamo walk, opaque car glass and
Blondie and Coco staying on the Skydeck. The original repo is read only: nothing in it is modified.

Target: Unity 6000.6.9f1 (Unity 6.6) with HDRP 17.6, Input System 1.20, Cinemachine (6.6), AI Navigation 2.0,
Animation Rigging, glTFast 6.21 and meshopt decompression. Project: `/Users/bob/scallywag-nights-unity`.

Status key:
- **Tested**: run in play mode through the editor bridge, and checked with screenshots or diagnostics.
- **Built**: compiles and is wired in, but not yet checked in play.
- **Partial**: some of it is migrated. The note says what is missing.
- **Not started**: nothing yet.

## Pipeline

| Three.js system | Unity equivalent | Status |
|---|---|---|
| — | `ClaudeBridge` (editor command bridge: refresh, packages, exec, play, screenshot, logs) | Tested |
| — | `Converter/convert-city.mjs` (geodata → triangulated cells + world.json, Unity coords) | Tested |
| — | `Converter/pack.py` / `unpack.py` (cloud → Mac sync) | Tested |
| GLB characters (Mixamo rigs) | glTFast import + `CharacterBuilder` Humanoid avatars + prefabs | Tested: 35 humanoids |
| `MOCAP` clips (CMU skeleton) | `CharacterBuilder.MocapClips` → Humanoid `.anim` (13 clips) | Built: clips generated, idle plays |
| Mixamo walk (owner's Walking.fbx) | Humanoid FBX import, in place, loop | Built: in the locomotion blend tree |
| — | `BuildScript` macOS (universal) / Windows x64 | macOS: see "Builds" |

## World

| Three.js system | Unity equivalent | Status |
|---|---|---|
| `BRICKELL_GEOGRAPHY` 250 m chunks (water, river, land, roads, sidewalks, markings) | `CityStreamer` (threaded load, lazy MeshColliders) | Tested |
| `loadMappedBuildings` (4,557 extruded footprints) | Converter walls (style × district) + roofs; `CityStreamer` | Tested |
| `mappedNeonEdges` (tower neon trim) | Line meshes, `Neon_*` HDRP Unlit | Tested |
| `DISTRICT` zones from `playtest-territories.json` | `WorldData.Zone` / `ZoneName` | Tested (HUD shows district) |
| District roofs, land, roads, sidewalks | `CityMaterialBuilder` (per-zone materials, normal maps, raised kerbs) | Tested |
| `ARCH` facade window shader (per-building palettes, rooms switching on and off) | 4 styles × 2 variants × 7 districts: recessed windows, reflective glass, lit rooms with curtains and blinds; shopfront ground floors with signs; parapets and roof plant | Tested. Rooms don't switch on and off over time yet |
| `TOWER` (Scallywag Tower, Skydeck, pool, bar, helipad) | `Landmarks` places tower.glb on its real lot | Tested |
| `SKYDECK_STAFF` Blondie and Coco stay on the Skydeck | `Landmarks.Staff` | Tested: both stand on the deck |
| Street lamps (`buildLighting`) | `StreetLights`: 6,356 instanced lamps, 28 real spot lights | Tested |
| `M2099` air: sky gradient, fog, night | HDRP Volume: gradient sky, fog, bloom, ACES, SSR, SSAO, moon | Tested: needs tuning |
| Street trees (`M2099.STREET`) | `StreetProps`: 4,538 palms on main streets and 22,686 across open land (lawns in Brickell, Edgewater, Downtown) | Tested |
| `ORIGINAL_ARCHITECTURE`, placements, infill, background skyline (city.glb kit) | — | Not started: the kit is imported, nothing is placed yet |
| `PORTHQ`: police HQ, mech works, precincts, warehouses, containers, towers, cranes | `PortHQ`: HQ tower, mech works with mechs in the bays, precincts, warehouses, container yards, watchtowers with searchlights, floodlights, painted signs | Tested: 66 structures placed (the original had more). No cranes or gate yet |
| `GROUND_FLOORS`, `WALKIN_STORES`, `BUSINESS_CATALOG`, `INTERIORS` | `Stores`: all 388 businesses with real openings, glass shopfronts, auto doors, signs, catalog interiors, clerks, purchases | Tested: walked into a store |
| Nightclubs per district (not the port) | — | Not started |
| `TRANSIT` (Metromover, Metrorail) | — | Not started |
| `CITY_WATER`, shoreline, yacht | Bay and river surfaces with moving ripples | Partial: no HDRP Water System, no yacht, no floating or sinking yet |
| Bridges and road decks | Deck heights in the traffic lanes only | Partial: no bridge geometry |
| Minimap and `city-map` street labels | — | Not started |

## Characters and animation

| Three.js system | Unity equivalent | Status |
|---|---|---|
| `CHAR_DB` cast without the 47 erased ids | `Data/cast.json` → `CharacterCatalog` (37 characters + 2 units) | Tested |
| The Artist (`the-artist.glb`) | Copied, not in the catalog yet | Partial |
| Cyborg, police mech, police drone (unrigged) | Static prefabs | Partial: they don't animate |
| Idle, walk, run, jump, fall, punches, kick, talk | Locomotion controller + Combat layer; models straightened to a true T-pose before rigging | Tested: idle, walk and run look natural |
| Sprint | Run clip at 1.6× | Built |
| Crouch, strafe, aim, recoil, hit, death, enter/exit vehicle, sit, dance | — | Not started: these clips aren't in the original game. They need Mixamo FBX clips, and drop-in import is ready (`Animations/Source`) |

## Player and camera

| Three.js system | Unity equivalent | Status |
|---|---|---|
| WASD and mouse look | `GameInput` (Input System, keyboard/mouse + gamepad, saved rebinds) + `PlayerController` | Tested: spawns, stands, grounded |
| Flight (X, Space up, C or Ctrl down, Shift boost), can't fly through buildings | `PlayerController` flight with a CharacterController; camera pulls back in flight | Tested: takes off and hovers |
| First/third person (V) | Cinemachine third-person follow with obstacle avoidance, aim camera, first-person camera | Built |
| Crosshair aim point | `PlayerCamera.AimPoint` | Built |
| `TELEPORT` to neighbourhoods | Phone ▸ Travel; `Diagnostics.District` | Tested through the hook (Port of Miami) |

## Traffic, NPCs and factions

| Three.js system | Unity equivalent | Status |
|---|---|---|
| `GEOTRAFFIC` lanes, hover cars, police one in seven, police only in the port | `TrafficSystem`: 8,405 lanes, 150 cars, hover 1.5 m | Tested |
| Signals | 253 signalised junctions, N-S/E-W phases with amber; `StreetProps` signal masts show the live state | Built |
| Spacing guard, no overlaps, yield to pedestrians and the player | Corridor check + spatial hash; solid car hulls | Partial: 0–8 near-overlaps per frame are still counted at merges |
| Opaque cars (every material replaced), headlights, tail lights, hover glow, police light bars | `TrafficSystem.Take` / `Dress` | Tested |
| `GEOPEDS` walkers on footways, turf casting, kerb waiting, unique named characters | `Pedestrians` (46 walkers) | Tested: 46 active |
| Gangs, alliances (Scallywags ↔ Ocho Kings), rivalries, intruder attacks | `Factions` + `Pedestrians` (gangs attack rival gang intruders on their turf; civilians flee gunfire) | Built: rules compile and run, no fight was observed yet |
| Bully and Papo invincible; DJ runs club drug operations | `Factions.Invincible` | Partial: invincibility only. Papo and the DJ have no models in the repo |
| Police: hologram commissioner, drones, CCTV, cyborgs, mechs, pursuit, escalation | `Police`: wanted level 0–5, cyborgs → drones → mech, port is restricted | Tested: units deploy and shoot; the player died and respawned. No commissioner, CCTV, cruiser pursuit or deployment ships |
| Combat: weapons (`GUNS`, `MELEE`, `GRENADES`), hit detection, health, cover | `PlayerWeapons` (the original gun table, crosshair hitscan, recoil, reload, fists), `Actor` health, respawn | Built: not fired in a test yet. All guns are unlocked for testing. No grenades, melee weapons, cover AI or gun models |
| `UZER` driverless taxi (phone, fare, rear doors, passenger view; Proph rides free) | `Uzer` on routed traffic cars (Dijkstra over lanes) | Tested: called, arrived, boarded, rode toward Downtown in passenger view. Drop-off not watched to the end |
| Player vehicles: hover rules (settle on exit, sink in water), helicopter | — | Not started |

## Game systems and UI

| Three.js system | Unity equivalent | Status |
|---|---|---|
| HUD (health, cash, weapon, wanted stars, district, banner), minimap with turning arrow and Uzer marker | `GameUI` (IMGUI) | Built: runs without errors, not looked at in a screenshot (bridge screenshots don't capture UI) |
| Phone (Uzer, fast travel, character select), full map, pause menu, settings | `GameUI` | Built: not clicked through yet. No inventory or key-rebinding screen |
| Save/load | `GameState` → `save.json` in the user data folder | Built: not exercised yet |
| Missions: Big Bro, Weston with Fi and Finley, Proph's yacht and fishing, The Artist's 100 walls, Red Notice, Damien Morgan | — | Not started |
| Skydeck music (optional local mp3) | — | Not started |

## Builds

| Target | Status |
|---|---|
| macOS (Apple Silicon + Intel universal) | Built again after this round: succeeded, 1.37 GB, 0 errors (`Builds/macOS/Scallywag Nights.app`). Not launched yet |
| Windows x64 | Needs the "Windows Build Support (Mono)" module in Unity Hub. Not run on Windows hardware |

## Known issues

- Cyborg units are static models: they slide rather than walk, and look small.
- The land surface everywhere except Overtown, Little Havana and the port uses paving flags. There is no grass,
  trees or kerb height yet.
- Large paved plazas between buildings are bare: the original's infill architecture and props are not placed.
- The GitHub repo `scallywag-nights-unity` doesn't exist yet. This session can't create repositories, so the
  owner must create it before it can be pushed.
