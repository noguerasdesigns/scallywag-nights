# Scallywag Air

A dedicated copy of the existing helicopter waits on Scallywag Towers' roof helipad. Bully's existing helicopter and tour remain separate. This service is visible even while general traffic and vehicles are disabled.

As a Scallywag, approach within 12 metres of the parked helicopter and press **T**, or click **Board helicopter**. Select **Go — Full Tour** after boarding. The aircraft climbs, cruises automatically, descends onto each reserved pad and waits 12 seconds. The route is Brickell, Brickell Key, Downtown, Overtown, Little Havana, PortMiami, then the tower. Stay aboard to continue, or exit at a landed stop. The completed tour parks back at the tower and can be started again.

These are the districts represented in the current playable geography. Not-yet-built districts such as Wynwood, Coral Gables, Coconut Grove and Miami Beach are not given unsupported landing sites. Reserved pad coordinates live in `geodata/scallywag-helipads.json`. Tower coordinates always come from the migrated tower landmark; no public tower map marker is added.

Neighborhood pads are 20 metres square, marked with a ring, H and SCALLYWAGS ONLY. Their complete footprints are checked against actual land, roads, buildings and relocated street props. Existing architecture and uploaded character models are unchanged. The original grid uses a local rooftop circuit as its compatibility route.

Flight is integrated into the existing game frame and camera. Player walking and combat input cannot move the passenger during travel. Airborne exits and area-transfer shortcuts are locked; the aircraft holds if destination floor loading fails. A 110 m/s cruise speed keeps the meter-scale tour practical. Games pause normally when unfocused.

Validation:

- `node tools/test-scallywag-shuttle.cjs`: access control, explicit Go, all six stops, return home, passenger attachment, exact landing, airborne exit lock and safe exit.
- `python tools/geo/validate_scallywag_helipads.py`: land, road, building and prop clearance.
- `tools/qa-shuttle.html`: ephemeral test passenger setup, real UI boarding/Go, live flight and landing inspection. It does not save membership changes.
- Existing Skydeck and imported Play As regression checks pass.
