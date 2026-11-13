# Scallywag Nights (Unity): development status and continuation checkpoint

The owner's full brief is in `docs/MASTER_DIRECTIVE.md`. This file is the persistent backlog and checkpoint it
asks for (§30): what is done, what was tested, what is blocked, and what comes next. Update it at the end of
every session. Section numbers (§) refer to the directive.

Status words: **Tested** = seen working in play mode (screenshot or diagnostics line). **Built** = compiles and
is wired in, not yet checked in play. **Partial** = some of it works; the note says what is missing.
**Not started**.

## How to resume (read first)

1. Unity 6.6 (6000.6.9f1, HDRP) project at `/Users/bob/scallywag-nights-unity`. The editor must be open for
   the bridge to answer.
2. The workflow is in `PLAYBOOK.md`: edit in the cloud copy, `python3 Converter/pack.py …`, commit the
   `part-*` files and `count` to `.sync/`, run `bash .sync/apply.sh` on the Mac, then
   `bash .sync/b.sh <id> refresh` and check `Logs/Editor.log` for new `error CS` lines.
3. Test hooks are in `Assets/ScallywagNights/Runtime/Diagnostics.cs`: `Report`, `GameInfo`, `AnimInfo`,
   `Store <n>`, `StoreFind <name>`, `Walk <m>`, `Release`, `CarView`/`Unfreeze`, `District <zone>`,
   `Skydeck`, `Fly 1`, `God 1`, `Uzer <place>`, `Heat <n>`.
4. To see what the player sees (with HUD), use computer use on Unity's Game view. The bridge's `shot`
   command does not include the HUD.

## Done and tested

| § | Feature | Notes |
|---|---|---|
| 4 | Whole mapped city streams (567 cells, 4,557 buildings) | Real street geometry from the original geodata |
| 4 | Raised kerbs, lawns and 27,000 palms; storefront ground floors; parapets, roof plant | Brickell, Edgewater and Downtown lawns |
| 4, 16 | **388 walk-in businesses** from the original data | Opening cut in each building; glass shopfront, automatic sliding doors, lit name sign, furnished interior from the 30-type catalog, clerk, counter purchases (food, medical, ammo, bank). Walked into the Apple Store Miami Worldcenter |
| 17 | **Nightclubs: 14 full venues, one or more in every mainland district** (Brickell: Scallywag Social Club, Overtown: Cobalt Quarter, plus the 12 in the data; none in the Port) | Beat-synced dance floor, moving lights, DJ booth, bar with bartender, lounge, rope line, door and inside security, 8–16 dancers, original house loop per club or a local MP3 playlist in `StreamingAssets/Music/Clubs/<club id>/`. The DJ (Sofia Moretti) plays Club Space. Player dances with N. Tested at Club Space and the Scallywag Social Club |
| 11 | Three original dance animations (Humanoid) | Crowd and player |
| 4 | Scallywag Tower and the Skydeck: lights, pool, lounge, dance floor, residents, helicopter, elevator (G) | Blondie and Coco stay on the deck |
| 4 | Port of Miami police HQ (66 structures) | No cranes or gate yet |
| 10 | Movement, sprint, jump, crouch, flight (X), first/third person (1/3) | Original key layout; the directive's layout (E, F, Tab, V) is not applied yet |
| 11 | Humanoid rigs for 35 characters; idle, walk, run | T-pose correction and avatar re-link fixed |
| 13 | Wanted level, cyborgs → drones → mech; port is restricted | |
| 14 | 46 pedestrians, turf-based casting, unique named characters | |
| 15 | City traffic (8,405 lanes), signals, opaque cars, lights | |
| 15 | Uzer driverless taxi | Called, boarded, rode |
| 21 | HUD, sharp minimap with a turning arrow, district name, controls panel | |
| 23 | Night lighting, window lights per building, signs | |

## Built, not yet verified in play

Weapons and hit detection (§12), gang attacks on rival intruders (§5), pause menu and settings, save/load (§27,
one slot), phone menus, full map, the macOS app (last built before the stores).

## Not started (major)

- §6–9, 18, 25: story campaign, the six character campaigns, missions framework, dialogue system, Timeline
  cinematics, AI Police Commissioner hologram, the DJ.
- §17: club mission triggers and the DJ's drug-trade role; per-club playlist manifests beyond the folder convention.
- §15: player driving, vehicle entry and exit, hover landing and sinking rules, faction vehicles, the yacht and
  boats.
- §19: fishing, graffiti (the Artist), arena, races.
- §12: cover, AI flanking, armor, explosions, difficulty.
- §13: CCTV cameras, deployment ships, police cruiser pursuit.
- §16: breakable windows, looting, building damage and repair (Overtown never repairs).
- §20–22: inventory, clothing, reputation UI, journal, main menu and character select screen, AudioMixer,
  footsteps, music system.
- §28: Windows build (needs the Windows Build Support module in Unity Hub; not tested on Windows).

## Known issues

- The DJ was among the 47 erased characters; she is restored only as the DJ at Club Space because the directive requires her. Undo by removing `dj` from `Data/cast.json`.
- The player's dance (N) has not been checked on screen yet.

- Store interiors are plain: fixtures are simple blocks with few goods.
- Cyborg units slide instead of walking.
- Cars still come within a few feet of each other at merges.
- Downtown plazas show lawn where the real ground is paved.

## Next session order

1. Mission, dialogue and cinematic framework (§18, 9, 8), then the first playable mission per character.
2. Player vehicles and hover rules (§15).
3. Fishing and the yacht (Proph), then graffiti (the Artist).
