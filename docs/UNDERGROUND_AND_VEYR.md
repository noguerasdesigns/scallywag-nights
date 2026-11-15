# The Underground and Veyr interiors

Implemented in the existing Unity `Miami2099` scene on ND Mobile. The pressure lift and beam use controlled transitions into one generated interior at a time. Surface geometry, the existing SeaDweller environments, vehicle mechanics, missions and Project NULL data retain their current files.

## 777 Southwest 9th Avenue

The existing building is `w414051391:0` in Unity. OpenStreetMap identifies the underlying way as the five-story El Bosque building at the requested address. The source map's metre-based projection places its street frontage along Southwest 9th Avenue. Runtime admission samples the side facing that street and requires the existing land collider, overhead capsule clearance and a nearby existing façade. The access prompt is a concealed service interaction. It adds no public map marker or exterior mesh.

[Addressed OpenStreetMap footprint](https://www.openstreetmap.org/way/414051391) · [Census Geocoder](https://geocoding.geo.census.gov/geocoder/)

### Play Mode route

1. Open `Miami2099` in Unity 6000.6.9f1 and enter gameplay as Bobby or another Scallywag. Reach 777 Southwest 9th Avenue just north of Southwest 8th Street. Approach the building from its street-facing side near Unity X 1055, Z 84 and look for the service-elevator prompt. The bridge command `bash .sync/b.sh secure exec ScallywagNights.SecureSites.SecureSiteManager.Status` reports whether the parcel approach is loaded and clear.
2. Press **E / Y** at the service point to enter B1. Walk to **Biometric and Retinal Scan** and press **E / Y** to unlock deeper floors and open the physical blast door.
3. Return to the lift lobby and interact with the floor selector. Each change retires the old level. **Return to Miami** is in the lift lobby on every floor.
4. On B5, Bobby can use the private fleet terminal. Live transport still requires physically authored Veyr locators. Loading a normal save taken inside returns the player to the approved surface approach.

### Five levels

- **B1 Security and Access** has a scanner, physical pressure door, security Borgs, surveillance desks, a pump console and protected floor controls.
- **B2 Hacker Operations** has eight departments with 192 workstations, server racks, staffed local stations and raised walkways. Police telemetry reads the current existing wanted tier. Veyr liaison and SeaDweller Communications have separate terminals.
- **B3 Borg Engineering** has eight work areas and 16 workers, including the Engineer, Security, Research, Maintenance and Network Borg roles. The five role rigs have different equipment and badge colors over the existing cybernetic base model. The laboratories contain assembly beds, arm geometry, diagnostics and charging stations.
- **B4 Scallywag Nexus** has a rotating spherical lattice, telemetry, server bays, cooling arrays and maintenance Borgs. Nexus remains subordinate to Bobby.
- **B5 Bobby's Command** has an elevated territory projection generated from the existing gang-boundary rings, the private fleet terminal, workshop, quarters, briefing room and other command stations. The Project NULL board preserves uncertainty around that storyline.

## Veyr interiors and authorization

A single identity gate accepts exactly `bobbybeyond`, `bob`, `bully` and `proph`. The implementation uses the live actor's stable ID and checks it before starting and completing a beam transfer. Papo, arbitrary aliases, display names, empty IDs and dead actors cannot start boarding. In this checkout the display-name alias Omar belongs to the existing `bully` identity. The literal `omar` is denied. No character was made playable or assigned a new identity.

The five generated interiors have eight named wings each, differentiated palettes and facilities, an arrival concourse, a return portal, a working gravitic gallery lift and an archive with 200 upright, horizontal and elevated pods. Each archive uses static occupant silhouettes and monitoring terminals. Visitors can inspect life-sign status. The occupants' origin and purpose remain unspecified. The Crown's imperial wing provides a peaceful Vaelith greeting. The Sovereign emphasizes military operations, the Obelisk uses a taller scientific volume and a longer lift, the Harbinger emphasizes engineering and defense, and the Watcher centers on surveillance and command.

A `VeyrBoardingPoint` accepts a ship type, a real exterior GameObject, and an optional beam visual. An inactive or unassigned exterior keeps boarding closed. An authored point should be placed on a validated landing surface, within the matching ship's network. An authorized player enters with **E / Y** and exits through **Return to Miami**. Return waits for the original surface to stream back in. The checked-in project has no Veyr hulls or reference sheets in the local Unity checkpoint or its Unity remote baseline, so the new interiors have no live ship locators. Temporary Play Mode fixtures are for validation only.

## Play Mode evidence

In Unity 6000.6.9f1, the scripted controller pass used the actual **Y** interaction for the service entrance, each floor, the retinal scanner and transit. It staged the player near individual interactables between checks. Existing land and wall colliders admitted the access point at (1055, 0.14, 84), 1.23 m from the face. A non-Scallywag identity was denied. B2 stayed locked until the B1 scan opened the physical door. The player remained grounded while moving on all five levels, the exterior streamer released its cells, and the return reinstated dry land. The snapshot retained the approved surface return coordinates.

A separate in-memory beam locator with a stand-in exterior validated each interior. It rejected Papo on all five locators and admitted the authorized IDs across the suite. Each interior exposed 200 pods, permitted an archive monitor interaction and returned the player to the surface. The Obelisk lift moved the player 13.7 m. This validates the controlled transfer and interior runtime independently of any live hull.

All four assemblies compiled with zero errors. Brief editor measurements after wing and pod activation were 2,275–2,279 MiB. These are total process allocations with the base game already loaded and provide no release FPS or long-session leak conclusion.

[Play Mode captures](underground-veyr/) show the five levels and the interiors. The interior tests used the temporary locator described above.

## Files and resource ownership

- `Runtime/SecureSites/SecureSiteManager.cs`, `SecureSiteLevel.cs` and `VeyrBoardingPoint.cs` contain access control, transitions, floors, wings, terminal interactions and population. Their companion Unity metadata records stable import identities.
- `GameBootstrap.cs`, `PlayerController.cs`, `GameUI.cs` and `GameState.cs` attach the feature, allow normal walking in the deep pocket, display the site name and preserve safe save coordinates. `VerticalLift.cs` accepts a local site whose support does not depend on the outdoor streamer. Existing callers retain their streamed ground requirements.
- Static architecture and pods are batched by sector and shared material. The animated Nexus uses one owned mesh, pod occupants have no controllers, and worker updates stop beyond 55 m. The pressure pocket releases its generated materials, meshes, labels and HDRP profile when it unloads. Existing shared assets stay in their original ownership.
- The remaining targets include real ship exteriors and compatible aircraft docks, a live panorama from each ship, final reference-sheet crew art, more lifelike task animation and schedules, more detailed residential and imperial rooms, and long-session and release-build profiling. The available environments use a bounded level and wing layout with visitor stations rather than simulating every activity and facility listed in the brief.
