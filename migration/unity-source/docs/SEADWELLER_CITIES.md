# SeaDweller cities

The five Abyssal Concord settlements run inside the existing `Miami2099` scene in Unity 6000.6.9f1. They stream into one dedicated deep-water pocket at a time. The depth and footprint are gameplay design values. The original Miami source supplies the geographic approach and identifies wet cells. It does not contain playable bathymetry at these depths.

## Where to go

- **Rivermouth** is the compact diplomatic and trading port at 120 m. Its geographic anchor is Unity X 3300, Z 490 at the Miami River mouth. Its waterfront access console is on dry land at X 3425, Z 700. The full surface map marks the airlock.
- **Nerevath** is the 840 m nominal capital at 520 m. Its anchor is X 4200, Z 540 in Biscayne Bay. The capital has the royal palace, a pressure dome, ring corridors and the Thalor Vex monument. King Thalor receives visitors inside the palace.
- **The Trench** is the eastern Atlantic stronghold at 1,050 m. Its anchor is X 6400, Z 1400. Armored blocks, breakwaters, patrol craft and a functioning checkpoint shutter form its military center.
- **Coralis** is the reef city at 330 m. Its anchor is X 4100, Z -1100 in southern Biscayne Bay. Branching coral towers surround its research garden.
- **The Drowned District** is the submerged ruin settlement at 270 m. Its anchor is X 3600, Z 790. Broken facade bands, vehicle wrecks, a salvage exchange and a navigable tunnel represent prewar Miami without flooding an existing neighborhood.

All five approach anchors fall on mapped water triangles. The console location falls on mapped land, outside source road and sidewalk polygons. Runtime support and capsule clearance decide whether it opens.

## Play Mode

1. Open `Miami2099` in the existing project on ND Mobile and enter gameplay. Open **M** or the controller map action to find the **Rivermouth airlock**.
2. Approach the two cyan posts. Press **E / Y** when the airlock prompt appears.
3. Use **WASD / left stick** to swim, **Space / A** to rise, **Ctrl or C / B** to dive, and **Shift / left-stick click** to swim faster. Use **V / right-stick click** for the existing camera toggle. Both map sizes show the active settlement when underwater.
4. At the entrance, speak to the Nereid liaison to accept the Accord courier cargo. Turn toward the docks and move across the five marked berths. The prompt names the destination. **E / Y** boards the shuttle for the selected city. The berth named as a return to the waterfront is the local city's berth.
5. Follow the Nerevath avenue past the monument into the palace and interact with King Thalor Vex. Delivering the cargo pays $70. Other liaison interactions sell a pressure tonic for $12 when the player has some missing health. The Trench shutter accepts Scallywag clearance or completed courier credentials.
6. Return through a local berth. The dry waterfront must finish streaming before the player disembarks. Saving at depth records the surface return point and preserves normal mission and inventory fields.

The editor bridge can show the currently admitted location without changing gameplay through `bash .sync/b.sh sea exec ScallywagNights.Underwater.SeaDwellerCityManager.Status` from the project root.

## Assets and ownership

The new `Runtime/Underwater` modules configure the city chart, generate sector-batched architecture and LOD silhouettes, create owned glass and collision meshes, stream city resources, and manage inhabitants, vessels and atmosphere. They reuse copies of existing HDRP materials and shared base meshes. A local HDRP profile applies depth fog while diving. Sediment is capped at 140 particles. Resident navigation runs at up to 20 Hz and omits actors beyond 160 m. Each settlement has one shared hull mesh for its procedural actors, passing vessels and passenger shuttle. Departure disables the old city before building the new one. Owned meshes, textures, materials, fog profile and audio all retire with it. Surface streaming unloads ordinary Miami cells while the player is in the deep pocket.

There are four integration changes in `GameBootstrap.cs`, `PlayerController.cs`, `GameUI.cs` and `GameState.cs`. No source map, water materials, aerial traffic assets, landmarks or project settings form part of this change. `SCALLYWAG_SEADWELLERS=off` disables the feature at launch. `SCALLYWAG_UNDERWATER_FX=off` disables the local fog, particles and ambient audio.

## Verified in Unity

The editor compiled the C# assemblies with zero errors. A save-isolated Play Mode run entered Rivermouth from its admitted surface console and used the real controller interaction action at each berth. The test staged the player next to the interaction points between independent checks. All five destinations registered one active city, zero remaining surface cells after settling, working seabed collision and measured forward swimming, ascent and descent. The test confirmed pressure-dome ceiling collision from the inside, the $70 courier award, a completed-clearance gate opening, a $12 health purchase and a streamed return to dry land. The underwater save snapshot resolved to the shore console. No gameplay runtime exceptions appeared in that pass.

Four-second editor samples measured p50/p95 of 16.0/49.1 ms in Rivermouth, 13.2/35.2 ms in Nerevath, 11.2/34.3 ms in The Trench, 14.3/34.5 ms in Coralis and 11.5/34.5 ms in The Drowned District. Unity's process-wide allocated memory was 2,182–2,196 MiB across the samples. These are editor observations. They do not establish a release-build frame-time budget or long-session memory behavior.

[Five Play Mode views](seadweller-cities/) show the generated settlements. Full-resolution captures are in the project's ignored `Bridge/` directory.

## Remaining scope

The seven breeds use procedural articulated models because the referenced character sheets and models were unavailable in this checkout. NPCs use bounded local patrols, an envoy, a merchant and one starter mission. Full daily routines, settlement-to-settlement NPC travel, creature mounts, manual sub piloting, a larger diplomacy arc and extensive residential interiors are still open. The transit route is a moving local shuttle departure followed by a controlled transfer between loaded environments. It does not simulate swimming through hundreds of metres of uncharted geographic ocean. The existing checkout contains no identifiable Veyr mothership files or commits, so the five-ship regression cannot be verified here. No sky systems were edited.
