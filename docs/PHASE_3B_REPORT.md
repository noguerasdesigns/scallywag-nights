# Phase 3B — Interior Lighting and Environmental Realism

Date: November 8, 2026. Protected storefront/runtime implementation **`fe46cba`**; starting documentation checkpoint **`d4952d8`**. Four IDs only: Brickell jewelry `w435566455:0`, boutique `w300462441:0`; Downtown electronics `w467880487:0`, robotics `w300232869:0`.

**Disposition: investigation complete; production correction HELD. No production lighting or material change.** Controlled tests confirm unshadowed direct illumination inside rooms despite opaque blockers and a strong sunlight contribution to the bright robotics floor. The tested local floor shader removes too much directional input, including potential legitimate frontage light. It does not establish a safe realism correction under the acceptance criteria. Following the requested stop condition, it was not shipped; no Phase3C or citywide interior work began.

## Root-cause investigation and conditions

[Evidence gallery](validation/phase-3b/gallery.html), [80 raw records](validation/phase-3b/views.json), [read-only analysis](validation/phase-3b/summary.json), [reproduction/method limits](validation/phase-3b/README.md), [diagnostic-only probe](validation/phase-3b/probe.js). Production index SHA256 remains **`9117d17c4089e0196a5fd4f1ef9a696b105f647c2914faab0a26dbed9109087a`**, matching `fe46cba`. All tests run in a hash-verified temporary game document with memory-only localStorage and zero forwarded writes. There is no new production code, geometry, light, shader, texture, material, renderer setting or interaction.

The full set contains64 first-person controls (four stores × day13/night22 × eight variants) and16 third-person baseline/candidate views. Baselines use normal player/environment/camera/room behavior; diagnostic frames deliberately alter only the named contribution in the isolated document. 1280×720 game, DPR1, effect scale1, 1280×900 screenshots; identical existing QA-only adaptation suppression. Each view settles through normal gameplay before the diagnostic frames; no image editing/exposure adjustment. The eight variants are baseline, sun-off, hemisphere-off, floor emission-off, floor diffuse-only, floor/ceiling shadow eligibility only, raw render without composer, and a rejected floor-local no-directional prototype.

Global-light isolation is **test-only**: sun/hemi intensity is overridden for the rendered diagnostic frame and immediately restored in `finally`. It is not a global game change. Floor controls clone only that floor material, preserve the original reference and dispose the clone on the next job. Shadow flags are similarly restored. The raw-render control overwrites the test canvas with one additional direct render; it does not change production postprocessing configuration. A fresh normal reload clears all diagnostic state.

### Sunlight, hemisphere and material contributions

Nine visible deep-floor probes per first-person view read display RGB at fixed projected world points. The following are average display-space weighted RGB values on a0–255 scale, **not physical luminance or additive illumination energy**. Clipping and the nonlinear presentation path prevent treating percentage differences as energy shares.

Daytime baseline → sun-off values:

- Jewelry: **152.8 →70.2**.
- Boutique: **164.0 →69.8**.
- Electronics: **153.1 →74.0**.
- Robotics: **255.0 →156.8**; all nine baseline deep-floor probes are clipped white.

Turning off hemisphere fill reduces the three darker floors to123.7/135.1/121.5, while robotics remains254.7 because it is still near clipping. It contributes, but that saturated reading cannot quantify its true share. Disabling floor emission leaves jewelry146.5, boutique157.8, electronics145.9 and robotics255.0; switching only floor roughness/metalness to diffuse-only leaves140.2/141.4/149.3/255.0. Thus floor emission or specular response alone does not explain or solve the worst case. The original floor colors remain0x293139,0x293139,0x26354b and0x60736e; no floor was secretly white/recolored.

Night baseline → sun-off values are jewelry66.9→54.3, boutique68.1→53.4, electronics69.9→57.5 and robotics143.9→119.2. The existing night sun intensity remains0.45 rather than zero, and the daytime/night environment inputs are preserved, not “fixed” globally. The two pooled interior lights remain at the same intensity1.4, positions, range18 and decay2 throughout the normal baselines. Original floors, furniture and room boundaries remain visible, with the robotics daytime floor showing the confirmed loss of detail.

### Existing geometry blocks light paths, but default lighting does not use those shadows

Existing opaque room-shell rays were traced toward the actual sun/rim directions. At all four stores, **all nine deep sample positions per room (Z7/10/13)** have an opaque room-shell blocker toward the sun. Recorded hits identify the ceiling or wall/trim; these are existing meshes, not fabricated occluders. Nevertheless, the normal floor receives a strong direct-sun contribution, demonstrated by the sun-off captures.

The recorded default state is `shadowMapEnabled:false`, `sunCastsShadow:true`, `floorReceivesShadow:false`, `ceilingCastsShadow:false`. Enabling only the room floor/ceiling eligibility flags in the temporary document leaves mean daytime values approximately153.0/164.3/153.2/255.0 — effectively unchanged from baseline. Flags cannot supply shadow maps while the renderer's default shadow path is disabled. No global shadow-quality option was enabled as a production fix.

Near the frontage, some shell rays are unblocked: electronics atZ0.2 and robotics atZ0.2/1 include side-glass positions X±5. The boutique also has unblocked rim-light shell paths. **These are potential glazing paths, not full city-to-sky visibility certificates:** the ray test excludes separately registered door leaves, detailed furniture and neighboring buildings. A blocked room-shell ray is sufficient evidence of a room obstruction; an unblocked one is not proof of unobstructed sunlight through the entire city. A safe local correction must distinguish those cases rather than remove every directional contribution uniformly.

### Postprocessing is a contributor to presentation, not the sole source of the white floor

The raw-render control bypasses the composer only in the diagnostic document. Daytime mean values become163.7/174.2/163.8/255.0. **Robotics is still clipped white without bloom/grading**, so reducing global bloom/tone mapping would not isolate the underlying direct-light visibility problem. The normal composer can change contrast/brightness, but this comparison is not a linear pass-energy measurement. Its soft shoulder, highlight tint, contrast and final clamp remain untouched in production.

## Local candidate and why it was not implemented

The smallest candidate evaluated was a **clone of the selected existing floor material**, retaining color, emission, roughness/metalness, original geometry and all room/furniture/sign/door data. An `onBeforeCompile` diagnostic hook in the actual pinned r128 `lights_fragment_begin` chunk zeroed directional contributions for that floor only. It added no light or geometry and did not mutate the shared material. The shader chunk and exact method name are retained in the evidence; the completed test set recorded no shader compile errors.

It removes the bright wash, but it is a blanket directional suppression, not geometry-aware occlusion. Daytime floor means fall to66.3/66.9/71.6/149.7; night50.1/49.9/53.5/111.5. It also removes rim input and potential valid frontage daylight and darkens the already readable darker-floor rooms while their walls/furniture keep the original lighting response. First- and third-person day/night comparisons document that mismatch. Visibility alone is not proof of realistic or safe lighting.

**Rejected for production:** it cannot satisfy “local realism without artificially darkening usable rooms or losing valid light paths” merely by looking better on the worst floor. No arbitrary brightness multiplier, albedo reduction, new ambient light, global quality switch or material recolor was substituted to force a result.

A potential next local design would apply directional visibility only where the existing room actually blocks that direction, retain valid frontage/glazing light and original material response, and account for door state and furniture. That requires a separate validated occlusion approach and resource/camera/streaming acceptance, not an unverified shader shortcut. No such safe correction was established in this phase; no further production implementation was attempted.

## Gameplay, collision, reconstruction and protected systems

No production behavior changed, so [Phase3A's24/24 actual-player cases](validation/phase-3a/after-doors.json) remain the relevant baseline for four stores × first/third-person × smallest/standard/largest supported collision envelopes. Those cases exercised closed blocking, automatic opening, walked entry, aisle navigation, exit and reclosure with zero unsupported/headroom samples. **They are historical evidence, not24 newly rerun Phase3B movement cases.** Current store/collision regressions pass; the entire production index/modules/assets remain unchanged from the tested sign implementation.

All80 diagnostic records preserve original store specs/names, layouts, shell/detail collider boundaries, door styles/leaf dimensions, ceiling geometry and corrected sign identity. Material-control differences are the explicitly named temporary test variables only; original floor color is preserved even in the candidate. First/third-person baseline and candidate views show existing boundaries/furniture, and the raw evidence retains camera/player positions and exact settings.

After all diagnostics, a fresh untouched normal document ran [three existing store streaming cycles](validation/phase-3b/normal-lifecycle.json):12 near visits plus three far stops. Detail unloads at distance and reconstructs with original business identity. Store-root/sign/texture UUIDs remain stable within that session, each store retains exactly one corrected sign, and original floor roughness/emission plus default shadow state are restored. There is no missing/duplicate room or sign in those checks. The Phase3A automatic door/interaction code, source floors/ceilings/furniture, collision and supported-body definitions are exact. No diagnostic clone is imported into production.

**Outdoor, neighboring interiors, Skydeck, police facilities and all other systems:** production source/data/materials/render settings are byte-identical to the protected runtime. Therefore this investigation introduces no outdoor or other-interior change. Diagnostic sun/hemi/raw-render controls deliberately change the temporary document's rendering to isolate a contribution and must not be misrepresented as an unchanged-outdoors product proposal. The local candidate itself modifies only one temporary floor material, but whole-screen postprocessing and valid frontage paths still need evaluation before any future release. No new outdoor/neighboring-area acceptance is claimed for that rejected candidate.

## Resources and frame-time evidence

**Production additions: zero.** No new production shader program, material, geometry, texture, light, draw submission, collision index or update loop is installed. The protected four signs, original floor colors and existing shared assets remain intact. There is no new resource lifecycle/cache policy or save format.

Diagnostic material variants temporarily own one cloned floor material at a time; only that clone is disposed when advancing. The no-directional candidate compiles a separate test shader variant. Framebuffer readbacks synchronize GPU work, and raw-render issues an extra draw; those measurements cannot represent normal gameplay performance or a safe candidate's release cost. No performance advantage or accepted cost is claimed for the rejected shader.

The fresh normal streaming smoke run records120 warmed intervals per store visit: p50 approximately16.7ms, p95 range17.5–33.4ms, p99 range33.3–34.2ms. Final robotics return records1,737 draw calls,1,106,677 triangles,322,615,362 unique CPU geometry-buffer bytes,292 textures,79 programs and an approximately1.088GB JS-heap estimate. This is an **unchanged-runtime observational baseline**, not a before/after speed comparison, GPU-byte measure, controlled GC plateau or approved budget. Existing session/resource variance and all PERF-2B/PERF-01–03 holds remain open. The held Phase2B benchmark was not repeated to force a pass.

## Regression results

- [23/23 geographic checks PASS](validation/phase-3b/geographic-tests.txt), including protected HTML/geodata/model/creator before/after preservation.
- [8/8 focused checks PASS](validation/phase-3b/architecture-tests.txt): ground floors, architecture library, store collision, walk-in stores, facade apertures/door styles, passive facade ownership, surface cache and protected four-store sign layering.
- [Evidence validator](validation/phase-3b/analyze.py) passes80 records, source hash, save isolation, fixed quality/environment/camera, exact business/sign/layout/collision preservation, expected diagnostic inputs/shader patch and three normal streaming cycles.
- Completed diagnostic set and final normal-document console checks returned no captured error entries. Shader/CPU probes are test tooling, not general hardware or every-scene certification.

## Exact files, commit and rollback

Only `docs/PHASE_3B_REPORT.md`, its documentation/inspection fixtures and the C2-02 dependency note are changed. `index.html`, `tools/`, assets, creator data, geographic sources, shared materials, renderer, lights, business data and gameplay are unchanged. **`fe46cba` remains the protected sign/runtime implementation.** No production lighting rollback is required because no production correction was made. Closing/reloading the isolated diagnostic document restores the normal source; `storeSignLayer=off` remains available but is not a lighting rollback and is not needed for this investigation.

The final report/evidence commit is recorded separately in Git history. To remove the investigation documentation, review a revert of that documentation commit only; do not revert `fe46cba`, reset saves or discard the protected signs. C2-02 remains OPEN / CORRECTION HELD. Phase3B's improvement acceptance is **not passed**: root cause was narrowed, but no safe local production correction was demonstrated. No Phase3C or citywide lighting rollout is authorized or started.
