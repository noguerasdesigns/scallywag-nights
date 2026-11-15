# Scallywag Nights (Unity): development status and continuation checkpoint

The latest vertical-city work and remaining acceptance tests are recorded in [Vertical City implementation checkpoint](docs/VERTICAL_CITY_STATUS.md). The older entries below describe the original Unity migration.

The owner's full brief is in `docs/MASTER_DIRECTIVE.md`. This file is the persistent backlog and checkpoint it
asks for (§30): what is done, what was tested, what is blocked, and what comes next. Update it at the end of
every session. Section numbers (§) refer to the directive.

Status words: **Tested** = seen working in play mode (screenshot or diagnostics line). **Built** = compiles and
is wired in, not yet checked in play. **Partial** = some of it works; the note says what is missing.
**Not started**.

## How to resume (read first)

1. Unity 6.6 (6000.6.9f1, HDRP) project at **`/Volumes/ND Mobile/scallywag-nights-unity`** (external drive; the
   only copy). Git branch `unity` of `noguerasdesigns/scallywag-nights`; never touch `main`. The editor must be
   open on this project for the bridge to answer.
2. The workflow is in `PLAYBOOK.md`: edit in the cloud copy, `python3 Converter/pack.py …`, commit the
   `part-*` files and `count` to `.sync/`, then on the Mac `bash .sync/cycle.sh play` (unpacks with
   `apply2.sh`, recompiles, reports new `error CS` lines, re-enters play mode). The drive will not create
   `.sync/sync.tar`, so `apply.sh` no longer works there; and a file created on the drive can take a second
   to become readable.
3. Story data is generated: `python3 Converter/canon_source.py` (canon registry + cast sync) and
   `python3 Converter/story_source.py` (campaigns, missions, dialogue, cinematics, events; it refuses to write
   data that breaks canon, e.g. Bully or Papo as an enemy).
4. Test hooks are in `Assets/ScallywagNights/Runtime/Diagnostics.cs`: `Report`, `GameInfo`, `AnimInfo`,
   `Store <n>`, `StoreFind <name>`, `Walk <m>`, `Release`, `CarView`/`Unfreeze`, `District <zone>`,
   `Skydeck`, `Fly 1`, `God 1`, `Uzer <place>`, `Heat <n>`; story: `Launch <campaign>` or `Launch free:<character>`,
   `Mission`, `Menu`, `Cine <id>`, `CineAt <id> <shot> <freezeAfterSeconds>`, `CineHold 0|1`, `SkipCinematic`,
   `GoMarker`, `NearContact`, `Interact`, `Say <choice>`, `KillHostiles`, `Retry`, `HackHold <s>`, `TagHold <s>`,
   `WallSpot`, `FishSpot`/`FishPress`/`FishAuto`, `Crouch`, `Behind <m>`, `Stealth`, `Givers`/`GoGiver`,
   `Events`, `ForgetWorld`, `GodTier`, `Hostility <turf> <zone> <intruder>`, `SaveSlot`/`LoadSlot`/`SlotInfo`.
5. To see what the player sees (with HUD), use computer use on Unity's Game view. The bridge's `shot`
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

## Story, canon and missions (canon directive in `docs/CANON.md`)

| Feature | Status | Notes |
|---|---|---|
| Canon registry `StreamingAssets/Story/canon.json` (28 characters, 10 factions, rules) | **Tested** | Factions read alliances/rivalries/God Tier from it; cast names and sides are synced from it |
| Faction rules: Ocho Kings + Scallywags allied; OT Boys vs Ocho Kings and Dragons vs Dogs fight anywhere; others defend turf | **Tested** (`Hostility` hook) | |
| Bully and Papo God Tier | **Tested** | 10,000 damage leaves them at full health; spawning them as an enemy is refused in code and in the data generator |
| Mission system: talk, goto, enter, kill, target, collect, escape, sedate, **takedown**, **hack**, **eavesdrop**, fish, **retrieve** (cartel package), tag (optionally limited to an area), recruit/companions, cinematic, wait | Built; hack, sedate, fish, tag, talk/choices, kill, collect, escape **Tested** | Fail on death or (for stealth steps) on being seen or getting police heat; retry with R |
| Side jobs offered by people in the world | **Tested** | Omar (poolside on the Skydeck, as a resident) and Bob (Brickell) give their jobs; the DJ at Club Space is wired the same way, not yet played |
| City history across campaigns + world events | Built | Every completed mission is recorded for good; `federal_pressure` (Proph + Joshua), `dogs_raid_fallout` (Dogs raid → Ben and Chen), `ochos_answer` (Big Bro's raid → ThaiKy) |
| Red Notice no-death run | Built | A death is recorded permanently; the journal shows the target list and run status |
| 18 signature cinematics | 1, 2, 3, 4 **Tested** on screen; 5 and 16 played through (subtitles checked, not inspected on screen); the rest Built | Actors, walking marks, chained scenes, holograms, subtitles, skip; residents of the same name step out of frame |
| Leadership batch: opening (Bob & Omar → Bully & Papo), Omar's *The Retired Legend*, Bob's *Beneath the City*, Bobby's *Ghost in the Grid* | **Tested end to end** | |
| Campaign first missions: Big Bro (2), ThaiKy, Proph, Joshua, Weston, Damien, Artist (2), Red Notice, Chen, Ninja, Dogs | Built | Earlier versions of Big Bro, Weston, Proph, Artist, Red Notice and Damien missions were tested before the canon rewrite; the rewritten ones still need a play-through |

Placeholder bodies (documented in `canon.json`): Bob uses El Patron, Ben/Chen/Ninja use Dragon bodies, the Red
Notice lead uses the Fugitive and his identity is not defined in canon, Hale uses the Bookie, his bodyguard the Bouncer.

## Built, not yet verified in play

Weapons and hit detection (§12), gang attacks on rival intruders (§5), pause menu and settings, save/load (§27,
one slot), phone menus, full map, the macOS app (last built before the stores).

## Not started (major)

- Missions 2+ for most campaigns and campaign endings; Bob's tunnel site has no construction set yet (Bob stands
  in a Brickell park); no drivable truck for Joshua (deliveries are on foot or flying).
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

1. Play through the rewritten faction campaigns in order: ThaiKy and Big Bro (and the `ochos_answer` event),
   Proph and Joshua (and `federal_pressure`), Dogs (and `dogs_raid_fallout`), Chen, Ninja, Weston, Damien,
   Artist, Red Notice; fix what breaks.
2. Bob's tunnel construction site; the DJ's side job.
3. Player vehicles and hover rules (§15), then Joshua's truck.

## Session log — 13 Nov 2026 (Phases 3–5)

**Verified in play (bridge harness, 13 Nov evening):**
- Phase 3: editor Play → street-level Brickell spawn (after the opening has been seen once; PlayerPrefs `seenOpening`, opt out with `editorQuickStart`=0). Third person 4.2 m behind, V/first person at eye height, switch keeps position. Story starts for every campaign on the map (gold = yours, pink = "Play as …" which relaunches as that lead). Walked quay → gangway → yacht deck → ring → E → cinematic → Joshua dialogue → fish ×2 → package → handover (+$30) → Skydeck → complete; Bully side job (+$600). Save/load slot restores missions, cash, position, history. Death → Brickell respawn, −10%.
- Test harness isolation: any bridge `Diagnostics` call sets `GameState.Harness` → saves go to `harness-save*.json`, city history in memory only; reset every Play. The real `worldHistory` that earlier automated tests had filled was cleared.
- Phase 4: faction rule matrix (zones 1 Brickell 2 Downtown 3 Overtown 4 Edgewater 5 Little Havana 6 Port); Overtown trespass → bark warning at ~21 m → crew attacks ~6 s later, civilians flee; shipment and raid events run and resolve; Downtown gunfire → camera sighting, wanted 3, units 3→7, search at last known, no tracking after escape; reputation and Overtown building damage survive save/load; Bully/Papo survive 10,000 dmg; 33–49 fps during an event (editor).
- Not yet tested: leave/return district duplicate check; disguises.

**Changes this session:** ProphYacht (mega yacht), harness isolation, editor quick start, cross-campaign story starts, character id validation, gang hangout crews + closer pedestrian spawns, Big Bro Overtown-only, police heat decay retune, BuildingDamage (Overtown permanent), Diagnostics hooks (NearestGang, Damage, FireAt free-fire).

**Next:** Phase 5 Batch A (player hover-vehicle driving: enter/exit, 5 ft hover, settle on exit, water sinks, chase/cockpit cams, lights, sound), then B–D; then architecture graphics pass.
- Phase 5 Batch A (hover vehicles), verified: F beside a traffic car takes it (police cruiser = heat; civilian only if witnessed); hover holds 1.45–1.55 m while driving; throttle/brake/steer move it; collisions stop it and cost health; F at low speed exits → car lowers to 0.09 m on the pavement and stays parked ("F · Get in"); driving off the quay over the bay → "no ground" → car sinks → you're put back on the last road. Fishing prompt no longer shows in a car. Not yet verified on screen: cockpit view (V), brake-light swap, engine hum, intersections with player car.

## Outbreak system (13 Nov, late) — Runtime/Outbreak/
Verified in play: 3 cemeteries built on reachable ground; ritual → Outlanders gather → rig charges → 8 rise from graves; zombies stay on the ground (ground-following + no-floor hold), chase/attack peds, gangs, Outlanders and the player; gangs fight back; player kills counted, bounties + containment reward; zombie kills don't raise police heat; Papo hit by undead, stays 100 HP; Dead Zone in Little Havana → stage 3 → ThaiKy + Ochos + Scallywag bodyguard respond (11 kills); Low cap held at 19/30 during Black Resurrection; z_bigbro "Dead Territory" completed (+$800); ZClear leaves nothing live; ~42 fps editor.
Not verified: climbing over a building on screen, crawler/stalker visuals, Midnight Sprint arrival, Cemetery Siege, stage 4 police mech, the other five missions end-to-end.
Queued next: GTA-style camera & shooting overhaul (user brief, 23:12).
