# Phase 1 — Autonomous police surveillance and response

Checkpoint: `checkpoint-before-police-command-cb5dce1`. This extends the playable Three.js game. It does not rebuild geography, replace models, enable ambient traffic or repopulate gangs.

## Audit and integration

Reused the existing CCTV and drone props; cyborg model and character rig; uploaded police mech; WARSHIP transport; Port HQ locations; weapon, hit, explosion, car damage, riot loot, arrest, building scorch/repair and storefront systems; geographic road data; swept collision; actor placement identities; Scallywag protection and Red Notice stealth.

The old beside-the-fight war dispatch and direct player-position pursuit are redirected to confirmed surveillance incidents. Legacy source remains available at the checkpoint, but its instantaneous dispatch is not active. War actors, faction combat, territory geometry, city architecture, water, character assets and hover-vehicle physics remain intact. New law-enforcement personnel are exclusively cyborgs, drones and mechs. Existing allied-agency character assets are not deleted or restyled.

## Implemented

- 160 deterministic cameras sampled across existing road coverage, with configurable range, horizontal/vertical FOV, pitch, yaw, health and operating state. Existing poles are reused where nearby; other sensors have pooled slim mounts. Shared camera geometry and instancing avoid individual material/geometry copies.
- Analytic 3D building occlusion, spatially indexed static obstacles and nearby live colliders. Visibility is conservative: building bounds can occlude more than the visual mesh, but never deliberately grant through-building vision.
- Visible pedestrian/weapon/vehicle tracks with IDs, confidence and timestamps. Possessing a weapon or belonging to a gang does not itself create an offense. An observed explosion does not identify an attacker hidden from the observer.
- Per-suspect incident records, last-known positions, confidence, wanted levels 0–6, search, reacquisition, gradual decay and pursuit termination. Records are capped; reports are bounded and expire rather than becoming retroactively witnessed.
- Level 1: one tracking drone; level 2: two drones; level 3: two cyborgs; level 4: four tactical cyborgs; level 5: one mech in addition; level 6: a transport with four additional carried cyborgs. Reinforcement assignments are deduplicated and constrained by a finite fleet.
- Pool capacity: six drones, twelve cyborgs, two mechs and one transport. Models instantiate lazily. Units originate at PortMiami, or resume their saved physical positions. No suspect-side spawning or catch-up relocation.
- Physical routes use the existing 18,295-node road graph, including mapped Port connections. Ground units reuse steering and swept collision without the generic stuck-teleport helper. Blocked segments trigger bounded replanning and diagnostics, not teleportation. Aircraft use the same geographic corridors with swept body clearance and existing asset dimensions.
- Drones patrol at a nominal 6.1m over local ground/deck, temporarily climbing when clearance requires it. Search routes derive from the last-known road area. Aircraft physically return to base; cargo remains carried during return and drops using a timed descent. Cyborgs retain twice-normal running speed.
- Existing mech indestructibility and Scallywag protection remain active. Police target confirmed suspects, not every gang member nearby. Existing stealth and Skydeck protections are retained.
- Damage can disable cameras and drones/ships, and incapacitate cyborgs. Finite repair timers restore units in place before their physical return. Generic NPC respawn is excluded for command-managed units.
- Existing storefront glass can shatter and lose its collision; entering a broken store and pressing **G** loots bounded stock using existing cash. Looting reports only when witnessed. Camera and storefront damage, legacy scorch damage, stock, suspect records, fleet positions and transport cargo relationships persist.
- Businesses/cameras outside the existing Overtown area labels repair; Overtown-labelled damage remains until explicit restoration. The existing burnt-building system is reused rather than introducing mesh fracture.
- Central AI command has a Port holographic interface. No commissioner/hologram model exists in the supplied extra asset, so it uses a lightweight holographic command panel, without replacing a character.

## Configuration, debug and saves

Policy is centralized in `tools/police-command.js`: severity, thresholds, fleet capacity, cadence, ranges, influence, repair and search intervals. `CC_GAME.policeCommand` exposes reporting, camera disable/restore, business damage/looting, route inspection and debug controls.

Enable developer visuals with `/?layout=geographic&policeDebug=1`, or call `CC_GAME.policeCommand.debug(true)`. Normal play has no debug overlay. Debug shows camera sectors, drone ranges/routes, suspect IDs, levels, last-known positions, incidents, origins, destinations, travelled distance, response timing, unit state, blockage and performance metrics.

Normal saves use `scally_police_command_phase1_v1`. The developer harness adds `policeTest=1` and uses `scally_police_command_qa_v1`, so test crimes do not create wanted status in normal play. Simulation time pauses with the game; no off-line crime simulation is introduced.

## Performance and tests

Camera/command work runs at 4Hz with a shared cap of 64 sight tests per tick. Nearby units animate normally; off-screen units use a configurable 0.125s motion step and hide distant visuals. Static geographic geometry, shared props and bounded pools are reused. There are no new dependencies, network services or reflection passes.

A browser sample with 160 cameras and six active drones measured **16.7ms median / 17.0ms p95**, with approximately **0.24ms** smoothed police update cost. This is a short local sample with developer visuals enabled, not a universal hardware guarantee or worst-case fleet stress benchmark.

Validation:

- `node tools/test-police-command.cjs`: unwitnessed incidents, FOV, 3D obstruction, event expiry, confirmed identification, last-known search, six levels, finite/deduplicated dispatch, no dispatch relocation, disabled cameras, decay, NPC suspects, save/restore and ray budget.
- `node tools/test-police-world.cjs`: deterministic cameras, mapped road references, real Port-to-mainland routes, altitude/speed bounds, disabled-unit continuity, integration guards, shattering/collision restoration, Overtown persistence, swept body clearance and projectile camera destruction.
- Live browser: witnessed gunfire produced level 1; repeated witnessed offenses produced level 6. Drone, cyborg, mech and transport positions progressed physically from the Port; carried cyborgs remained with the ship. Hiding behind an actual mapped building broke LOS, preserved the last-known position and switched to searching. An unobserved incident produced no record. Camera disable stopped coverage; loss of contact decayed wanted to zero.
- 33 applicable gameplay, imported-character, water, collision, architecture, storefront and police test files passed before commit; the navigation-map scope test is checked afterward. Four pre-existing harness failures remain: `test-bully.cjs`, `test-cast-membership.cjs`, `test-character-editor.cjs`, `test-port-police-hq.cjs`. They were already reproduced against the preceding checkpoint. The navigation-map scope check is run after commit because it compares the working tree with HEAD.
- Geographic runtime and all existing business identity manifests remain byte-identical to the checkpoint.

## Limits and follow-up

- The repository still has no authoritative neighborhood boundary polygons. Permanent-damage routing consumes existing provisional business-area labels within 60m, or an optional authoritative `CC_GAME.neighborhoodAt(x,z)` resolver. It does not invent or change territory boundaries. Importing authoritative labels is necessary for exact boundary-edge repair policy.
- Edgewater outside the current playable road coverage is not fabricated. Cameras cover the existing playable extent; further geographic expansion remains separate work.
- Official organization names and the exclusive Ocho Kings/Scallywag alliance are recorded as policy lore. Legacy gang IDs/names, relationships, territorial controls and existing conquest rules are not rewritten by this police phase.
- LOS uses conservative building bounds, not expensive per-triangle raycasts. Aircraft follow mapped corridors; narrow or disconnected routes can delay a response and are reported as blocked. No response is teleported to hide navigation problems.
- Existing supported commercial damage is integrated; this does not add global destructible mesh geometry to every generated building. Vehicle damage is observed and IDs are tracked; theft/ownership rules can call the reporting API when the game supplies a supported ownership event.
- Live validation demonstrated travel and cargo-in-flight. It did not wait through every citywide transport landing or exhaustively benchmark all 21 simultaneous units on every route.

## Files

Created: `tools/police-command.js`, `tools/police-world.js`, `tools/police-events.js`, `tools/qa-police-command.html`, `tools/test-police-command.cjs`, `tools/test-police-world.cjs`, this report.

Modified: `tools/sync-city-runtime.py` and `index.html` to bundle the focused modules, update the main loop, isolate managed units from legacy AI/hiding, preserve Port travel, retain permanent damage and display wanted levels correctly.
