# Scallywag Nights: Miami 2099 — Three.js

Active development is moving from Unity to Three.js in this same repository.
The existing browser game is the runnable starting point; this is **not yet feature parity with the newer Unity game**.

## Play without public website hosting

Use Node.js 22 or newer. No npm dependencies are required for the local game server:

```sh
npm start
```

Open **http://127.0.0.1:3000/?layout=geographic** for the geographic Miami world.
The original grid layout remains available at `/?layout=legacy`.
The game needs HTTP; double-clicking `index.html` is insufficient.
Existing libraries, fonts and some media load from third-party URLs, so this is not a fully offline package.

## Work and preview entirely from the repository

Open this repository in **GitHub Codespaces** using Code → Codespaces → Create codespace on main.
The included dev container starts the game on port 3000 and opens its preview.
Keep the forwarded port **private**. This is a development preview, not a deployed public website.
Codespaces is subject to your GitHub quota and billing; no Codespace or paid service is provisioned by this change.
Commit and push every finished change. A Codespace filesystem alone is not a GitHub commit.

`npm test` checks the game server; `npm run check:runtime` parses the inline game scripts.
GitHub Actions runs those checks on repository changes. Browser gameplay still requires visual validation.

## Unity preservation and migration

The `unity` branch remains the Unity project and rollback source. Do not delete or rewrite it.
See [Three.js migration status](docs/THREEJS_MIGRATION.md) for known gaps and source checkpoints.
Existing local Unity work is preserved; unpushed work is not automatically included in the remote branch.

---

## Historical browser-game documentation

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

SCALLYWAG NIGHTS - CALLE OCHO  (three.js, self-hosted build)

Upload this whole folder to any static web host (Netlify, Vercel, Cloudflare Pages,
GitHub Pages, or your own server) and open index.html through the site's URL.

  Netlify:  drag the "scallywag-nights" folder onto app.netlify.com/drop
  Vercel:   vercel deploy  (from inside the folder)
  Your own: copy the folder into your web root, e.g. /var/www/html/scallywag-nights/

It must be served over http(s). Double-clicking index.html from your disk will not
load the models (browsers block file:// fetches). To test locally run, inside the folder:
  python3 -m http.server 8000      then open http://localhost:8000

Folder layout
  index.html            the game (three.js r128 from CDN, all game code inline)
  models/chars/*.glb    the cast (binary GLB, meshopt-compressed)
  models/cyber/, props, the-artist   city, cars, tower, props, The Artist (.glb.txt = base64 GLB)
  cc/                   Character Creator library: base bodies, 563 garments/hair/accessories
                        (cc/f = women, cc/m = men), 49 skins, 61 eye colours, thumbnails, catalog.json
  cards/                character ID card art

Keys: L = Character Creator, F1 = controls.
Saved characters live in each player's browser (localStorage).
Clothing, hair, skins and eyes come from the MakeHuman community asset packs (CC0 / CC-BY);
CC-BY authors are listed under "Asset credits" inside the creator.

## Playing it from GitHub
Turn on GitHub Pages (Settings → Pages → Deploy from branch → main / root) and open the Pages URL.
(GitHub Pages on a private repo needs a paid plan; otherwise make the repo public or use Netlify/Vercel connected to this repo.)

## Source
- `index.html` — the whole game (Character Creator code is inlined between `<!-- CC:BEGIN -->` and `<!-- CC:END -->`)
- `tools/creator/` — Character Creator source (`cc-core.js`, `cc-ui.js`) and the Blender/MakeHuman build scripts used to fit the asset library

## Rendering performance
The default mode prioritizes smooth play: pixel density is capped at 1, HDR bloom starts
at 65% resolution and drops further after sustained slow frames, and live shadows are disabled.
Only three nearby point lights are rendered, with fixed light slots to avoid shader churn.
Offscreen NPCs skip rendering and animation while their simulation continues. Background
civilians and traffic are reduced to 20 and 18; gang and police populations are unchanged.
Reflections are captured once rather than refreshed during travel.

Open `/?quality=high` to restore the heavier visual settings and background population.
Open `/?profile` for a small live frame-rate and draw-call readout during local testing.

During play, the HUD displays the map, current character name, health, and a compact Menu button.
The menu opens options and Character Creator. Press Escape to pause.

## Model budgets
Imported characters are held to 65,000 triangles with a 2048 px colour map and 1024 px
normal and roughness maps. The gang casts, Dex, Thaiky and Bobby Beyond were previously
shipped at about 730,000 triangles with three 4096 px maps each (35 to 44 MB per file);
they are now 3 to 4 MB. The helicopter is 120,000 triangles. Blondie and Coco load from
optimized copies in `models/chars/`; `models/source-upload/` keeps the untouched originals.

## Architecture realism pass
`tools/architecture-realism.js` (inlined between `ARCH:BEGIN` and `ARCH:END`) rebuilds the
facade and storefront materials at load: colour, lit-interior, roughness/metalness and normal
maps drawn procedurally, with reflective glass, mullions, sills, window units and rain streaks.
Each window decides in the shader whether it is lit and in what light, so floors no longer
repeat. Flat concrete, panel and roof materials gain world-space stains and uneven wetness.
The legacy city also gets blade signs, podium billboards and blinking rooftop beacons in
four draw calls. Geometry, UVs and collisions are unchanged. `/?quality=high` doubles the
facade texture resolution. Run `node tools/test-architecture-realism.cjs`.

## Character motion
`tools/character-motion.js` (inlined between `MOTION:BEGIN` and `MOTION:END`) layers on the recorded
motion: walk and run hand over at the same point in the stride, fighters hold a guard stance between
strikes, hits bend the body along the blow, standing characters breathe, shift their weight and look
at whoever is near, talkers take turns, and dancers string five moves together on a shared beat.

## First person
`tools/fps-feel.js` (inlined between `FPS FEEL BEGIN` and `FPS FEEL END`): a crosshair that opens with
movement and sustained fire, a target readout, hit, headshot and kill markers, double damage to the
head, ejected brass, weapon sway, and arm IK that puts the player's own hands on the grip and
handguard. `tools/gun-models.js` rebuilds the M4 and the service pistol from bevelled side profiles
(rail, magazine, stock, sights, serrations), merged to one mesh per material. The crosshair and lock-on ring now show during play.

## Night and main character
The city is always a clear night with stars; rain, storm, snow, fog and haze are removed, and the
clock loops from 21:00 to 05:00. The player starts as Proph (`MAIN_CHARACTER` in `index.html`). The
Artist takes Proph's old place as a Skydeck regular and crew member, and stays available from Play As. Run `node tools/test-character-motion.cjs`.

## Character collision shields
Characters use swept collision shields against buildings and solid props, including fast
flight and knockback. Crowd separation rechecks walls, and overhead surfaces block
upward movement. Roof surfaces and rooftop glass railings are registered from the
visible city model. Run `node tools/test-collision.cjs` for collision regression checks.

## Transit
Walk to a station elevator and click the boarding button (or press G). Wait for a
stopped train, ride, and click Get off at any stop. These actions work with custom
player characters too. Nearby followers board with the player and leave with them.
Civilians walk to nearby Metromover stations; civilians and patrolling NPCs can board
stopped trains and get off after one to three stops. Passengers are hidden inside
the enclosed train cars, carried with the train, and excluded from street collisions.
Run `node tools/test-transit.cjs` for passenger lifecycle regression checks.

## Edit the cast and NPCs
Open Menu → Character Creator → All characters to search the full city cast,
including police, gang members, civilians, and custom NPCs. Save or Update applies
the editable appearance to all instances of that character, including shopkeepers.
Changes persist in this browser. Restore Original restores its imported model.
Imported models do not contain creator recipes: editing replaces their appearance
with the creator body and outfit rather than modifying the original sculpt directly.
Hair uses an opaque, depth-writing cutout material to avoid translucent strand overlays.
Run `node tools/test-character-editor.cjs` for cast-update and hair-material checks.

## Default gangs, classes, and weapons
Character Creator → Groups includes the five default gangs alongside custom groups.
Default gangs support persistent name, colour, fighting style, territory, and leader
settings, member appearance links, and Restore Default Gang. Editing preserves their
existing identities and does not create duplicate crews.

Body → Class assigns Shooter, Brawler, Stealthy, Necro, Caster, Shape Shifter, or Healer.
Class is saved archetype metadata on recipes and spawned actors; it does not yet grant
class-specific powers. Weapons separately assigns Unarmed, Pistol, Knife, or Baton,
applied when playing, spawning, or updating the character.

Torso clearance adjusts supported arm chains after posing and animation, using a
body-proportion-aware collision volume to reduce elbow, forearm, and hand penetration.
Run `node tools/test-groups-weapons.cjs` plus the other `tools/test-*.cjs` checks.

Default cast members can also be deleted with Delete. Their NPCs and roster entries
stay removed after refresh in this browser. Open Deleted → Restore character to undo.
Run `node tools/test-character-deletion.cjs` for deletion and restoration checks.

## Bully
Bully uses the supplied textured model in its authored pose (the asset has no skeleton),
normalized to 2.1 metres. He is the Scallywags’ permanent second in command and a
God Tier NPC: damage, knockouts, arrests, and summons cannot remove him from
his Skydeck post. His scheduled helicopter tours are the exception. Deleting him through the editor remains reversible.

Bully’s seated pose uses a separate optimized model, loaded once and reused. He
sits for 45 seconds and stands for 20; Skydeck meetings bring him to his feet.
The source seated file remains untouched.

Run `node tools/test-bully.cjs` for immunity, location, leadership, pose switching,
and model triangle-budget checks. The seated model is reduced from 1,995,000 to
23,999 triangles and from about 70 MB to 2.9 MB.

Selecting Bully in All Characters shows his supplied model, with Standing and
Sitting previews. Edit appearance switches to the creator body and outfit. His
Skydeck seat has warm key and cool rim lighting within the existing light budget.

The replacement standing Bully model is optimized from 1,896,116 to 23,999
triangles, with textures capped at 2048 pixels. The original upload is untouched.

## Skydeck defense, respawning, and Bully’s entourage
All Scallywags on the Skydeck, including Bully and every O.F. model, shoot at
rival intruders and take no damage there. Their defensive shots defeat rivals.
Gang members respawn on their own turf; rivals lose their money and weapons.
Characters without a gang respawn at Calle Ocho Hospital, a marked neutral
building with a reception desk, nurse, and recovery beds. Its entrance is on
the map and reachable from the phone’s Go to Hospital button.

Bully keeps three O.F. models with him. Every three in-game hours he takes them
on a helicopter tour, returns to the helipad, and sits at a different Skydeck
spot. Tours wait while the player is using the helicopter or Bully is defending.
Run `node tools/test-skydeck-rules.cjs` for rule checks. The repeatable browser
checks are at `/tools/qa-skydeck.html` on the local server.

## Police robots
Cyborg patrol units use the supplied police-robot model, optimized to 24,000
triangles and about 3.9 MB. Their jetpacks have visible thruster flames, staggered
takeoffs, rooftop clearance, collision checks, and safe landings back on their
walking beats. All Characters → Cyborg Unit includes Standing and Jetpack previews.
Run `node tools/test-police-jetpack.cjs` and the police check in the browser harness.

## The Artist model
The supplied Artist mesh replaces the player’s appearance and is also visible in
All Characters. Its optimized mesh has 23,999 triangles and a compatible skeleton
with two arm chains, allowing the existing movement and combat animations to drive
it. The original uploaded file is preserved outside the repository.

## Supplied O.F. and Scallywag models
The O.F. cast now shares the supplied bikini model. Its extra lowered arm and
leftover fragments were removed and the opening closed; the resulting mesh has
22,903 triangles and one left/right arm chain. The raised-hand pose is preserved
in the Character screen, while gameplay uses the existing pool, dance, and combat
animations. The pirate model now represents Scallywag (24,000 triangles).

All three imports have compatible 25-joint skeletons and original-model previews
in All Characters. `node tools/test-imported-characters.cjs` checks skin weights,
arm chains, textures, and triangle budgets. Blender preparation sources live in
`tools/characters/`; original uploads are never overwritten.

## Building recipes

Every building picks up the realistic finish from one registry in `tools/architecture-realism.js` (inlined as the ARCH block):

- `FACADES` maps a material name to a facade style (`stucco`, `aqua`, `office`, `condo`). Any new material named `FAC_*` or `SKY_*` is styled automatically, with lit rooms behind the glass. `TILE` rescales a model whose UVs are not 12 m per tile (the tower uses it).
- `WEATHERED` lists concrete, stone, roof and trim materials that get streaks, formwork joints and a street-level splash zone.
- New model: call `ARCH.upgrade(root)` after `cyberMat(root)`. New material made in code: `ARCH.finish(material, amount)` for concrete or `ARCH.style(material, 'office')` for a facade. The city, street kit, Scallywag tower, jail and HQ, generated map buildings, ground floors and walk-in stores all go through these.
- Interiors: `LM({ map, rough, metal })` returns a lit material and derives a normal and roughness map from the painted canvas, so a new room recipe only needs a `TEXS` texture. Rooms get skirting, cornice and a panelled ceiling from the `trim` field of their recipe.

## Streets, Skydeck, planting, windows and characters

All of this lives in `tools/architecture-realism.js` (the ARCH block) unless noted, and is applied by `ARCH.upgrade(root)` from the material's name.

- **Streets and sidewalks** (`GROUND`, `ground()`): asphalt, paving and road paint are shaded in world space, so nothing tiles. The road is dry: puddle meshes are hidden and the wet maps and road reflections are gone. The block grid places wheel tracks, oil lines, utility repairs, cracks and drain grates on the road, and concrete slabs, a brick strip along the kerb and tactile pads at the corners on the sidewalk.
- **Skydeck**: hardwood decking, glass mosaic and veined marble use the same `ground()` kinds; `pool()` adds moving caustics and ripples; the pool and bar light the deck (`TW.deckLights` in the tower loader).
- **Trees and planting** (`FOLIAGE`, `foliage()`): palms and shrubs sway in the breeze, and fronds, trunks and beds get varied colour, leaf-scar rings and the odd dry frond or flower.
- **Windows**: lit windows show a room with depth, part-drawn blinds, curtains, the occasional figure and a frame; dark panes catch the sky.
- **Different buildings**: `tagBuildings()` gives every vertex its building's seed, and the facade shader uses it to pick the cladding (brick, metal panel, fins, board-marked concrete or render), wall colour, glass tint, light colour and how many rooms are lit.
- **Characters** (`characterFinish`, `characterBounds` in `index.html`): maximum anisotropic filtering, fine skin and cloth detail up close, a skin sheen and a rim of city light, in one shared shader. Skinned meshes are now frustum culled with generous bounds, so off-screen characters cost nothing.

## Play locally

1. Get the game: `git clone https://github.com/noguerasdesigns/scallywag-nights.git` (or download the ZIP from GitHub and unzip it).
2. Start it: double-click `play.command` on a Mac, `play.bat` on Windows, or run `./play.command` on Linux. It needs Python 3, which Macs and most Linux systems already have; on Windows install it from python.org.
3. The game opens at http://localhost:8000/. Close the launcher window to stop it.

The first load fetches three.js from a CDN, so you need to be online. Use Chrome or Edge with hardware acceleration on.

## Storefronts, Overtown and the police patrol

- **Storefronts** (`storefronts()`, `shopVariety()`): the sheet holds 24 different shops and a row of plain ground floor (stone, dark glazing, a shutter, a residents' entrance). Each building opens shops on one side, sometimes the opposite side too, one bay in eight; every other bay is plain. Change the `8.0` in `shopVariety` for more or fewer.
- **Overtown** (`warZone()`, map layout only): the OT Boys polygon in `config/playtest-territories.json` becomes a mask. Inside it facades are shelled, sooted and boarded, the power is out apart from a few burning rooms, concrete is pocked and the streets are cratered. `ARCH.warZone([[x, z], ...])` marks another area. The grid city has no Overtown.
- **Police patrol** (`tools/police-patrol.js`, the PATROL block): one drone (`models/units/police-drone.glb`, 9,000 triangles, shared by all 25) holds station over every block. `PATROL.report(x, z, kind, y)` is called on player gunfire, any hit in a fight, explosions and gang wars: the two nearest drones put a searchlight on the spot and a police mech (`models/units/police-mech.glb`, now about 30 ft tall) flies in on thrusters, hovers about 7 m over the street at the scene and lifts away 22 seconds after the last report. It never lands.

## City pass, palms and foot sliding

- **City pass** (`furnish()` in the ARCH block): instanced, collidable street furniture on every block side (hydrants, litter bins, benches, kiosks, corner bollards, bin bags and cartons), glowing lamp heads with wider light pools, and a city glow low in the sky.
- **Palms** (`replant()`): the five flat blades per tree are replaced by a crown of eighteen arching fronds, each a folded card carrying a painted frond with its gaps cut out. About 580 triangles a palm, one instanced draw call for the city and one for the Skydeck.
- **Foot sliding** (`tools/character-motion.js`): the clips' stated speeds were wrong for the models (a planted foot covers 1.87 m per clip-second walking and 1.96 running, not 2.55 and 3.5). `locomotion` now lengthens the stride first (`stride()` swings each thigh further about its average direction) and then quickens the step; `measure()` watches the planted foot while a character moves and refines the figure per model. Measured slide, before to after: walk 28% to 2%, jog 44% to 0, full sprint 54% to 12%.
- **Fixes**: no visible twin of the character you are playing; a mech's own cannon fire no longer counts as a new incident; the bully test fixture matches the current Skydeck data.

## First person

`tools/fps-controller.js` (the FP block) is a feel layer on the game's single player step (`stepPlayer`) and single camera (`updateCamera`); third person is unchanged and V still switches.

- **Movement**: in first person the body faces where you look, so you strafe and back-pedal; you jog at once, Shift sprints only while moving forward, C or Ctrl crouches (lower eye, 1.9 m/s), Alt walks. Acceleration and braking are quicker than third person. Jumps and stops are now integrated with the mean of the old and new velocity, so they are identical at any frame rate.
- **Camera**: the eye follows the animated head eased, so mocap wobble does not reach the view; a small head bob driven by distance covered, roll into strafes and turns, a sprung landing dip, a wider view when sprinting, all reduced while aiming.
- **Weapon**: the viewmodel bobs with each step, dips on landing, lags in the air and breathes when still.
- **Mouse**: `[` and `]` change sensitivity in play (remembered). `FP.CFG.smooth` eases the look if wanted (off by default).
- **Interaction**: in first person the door prompt only appears for a door you are facing.
- **Footsteps** (both views): synthesised per surface (asphalt, concrete, wood, metal, tile, carpet, water) from the distance walked, with jump and landing sounds; quieter crouched.
- **Tuning**: every value is in `FP.CFG`.
- **Check**: run `FP.selfTest()` in the browser console. It replays the same inputs at 30, 60 and 120 frames a second (jog, sprint, stop, strafe, 180° turn, jump, crouch) and reports each figure and the worst difference; `pass` means under 8%. Last run: 4%.

## Jump animation

The jump is your Mixamo clip, `models/anim/Jumping.fbx`, converted for the game's 25-bone rig by `tools/fbx-to-mocap.js` (run with `tools/convert-jump.cjs`, which writes the result into `#mocap-data` in `index.html`). The converter aims each bone along the source bone's direction, because the two skeletons rest differently, and keeps only what the game needs: five frames of push-off, the airborne part stretched to the game's 0.62 s of air time, and six frames of landing. The run-up crouch is dropped because the game leaves the ground the moment you press jump. The previous jump is kept in the data as `jumpCmu`. The same converter will take other Mixamo clips with small changes to the frame selection.

## Proph's rig

Proph arrived with a template skeleton dropped in at round-number positions: the arm bones ran along the outer skin and the leg bones sat 5 to 7 cm in front of the legs, so shoulders and arms broke when they moved. `tools/rerig-character.py` (Blender's Python module, `pip install bpy`) gives him an inner skeleton fitted to his body and new skin weights:

- Horizontal slices of the mesh find the centre line of each arm and leg; standard body proportions set the height of each joint. Every joint moved, by 2 to 12 cm.
- Weights are recomputed with bone-heat weighting on a welded copy of the mesh and copied back by position, because the mesh is split along UV seams and would otherwise tear.
- Bone names and hierarchy are unchanged, so the game needs no changes. Run it as `python3 tools/rerig-character.py -- in.glb out.glb` on a plain (not meshopt-compressed) GLB. It expects a model standing with its arms hanging clear of the body.

The jump conversion now aligns only the limbs to the Mixamo clip; aligning the spine and collar bones as well rounded the back and dropped the shoulders.


## License

The original Scallywag Nights source code, tools and documentation are released under the
[MIT License](LICENSE). Copyright (c) 2026 NDBUILDS.

Third-party material in this repository is **not** covered by the MIT License and keeps its
own license, including OpenStreetMap data (ODbL 1.0), MakeHuman and Sketchfab Character
Creator assets (CC0 / CC-BY), the Mixamo jump animation, CMU motion-capture clips and the
3D models in `models/`. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for details.
