# Miami Noir · first integration pass

This pass uses the provided local gameplay recordings for first-person
conversation perspective, combat feedback, and the contrast between close
character framing and city views. The stills inform the cool-shadow,
warm-highlight HDRP grade. No reference footage, textures, or meshes ship in
the project.

- **Presentation:** The Miami Noir grade defaults on for the main city and city
  cutscenes. Toggle it in Pause → Miami Noir color grade. HDRP blends a
  temporary volume over the existing profile; underwater and secured locations
  keep their original treatment. No shared material or scene asset changed.
- **Dialogue:** Existing conversations honor the player's first-person mode.
  Third-person framing still uses the current speaker/listener pair, and the
  camera arm checks for obstructions. The existing lines, choices and
  consequences are reused. Fast advances invalidate old audio requests.
- **Cutscenes:** Actor-relative shots follow authored local look offsets.
  Anchored shots keep their existing tracking rules. A single temporary focus
  moves with the shot, and exiting restores the previous camera, controls and
  streaming owner. Shot changes and skips invalidate old voice requests.
- **Combat:** The center reticle briefly flashes amber when a shot removes an
  actor's health. It uses the existing resolved damage; there is no change to
  aim, spread, muzzle obstruction, ammunition, damage, or police dispatch rules.

## Play Mode evidence

Unity 6000.6.9f1 loaded Miami2099. All four assemblies compiled with zero
errors. The Play Mode probe used the runtime's save-isolated harness mode.
It checked the grade's zero and full weights, Skydeck cutscene playback and
skip cleanup, first- and third-person conversations and camera handoff, live
hitscan damage and ammo decrement, reticle timeout, and obstruction.

The preview pair uses the same camera position in *The Retired Legend*.
Character animation continued during the capture; compare fixed portions of the
frame when reviewing the grade.

[Existing grade](miami-noir/retired-legend-off.jpg) ·
[Miami Noir grade](miami-noir/retired-legend-on.jpg)

The pass does not cover the complete reference recreation: authored rain and
wet surfaces, new scene choreography, character sheets as 3D art, and a full
campaign/vehicle/mission regression remain open. Interactive dialogue voice
and timing were not comprehensively auditioned across all conversations.
