# Phase 2B — Performance Acceptance Investigation

Date: November 8, 2026. Runtime under test: `ddf0e81`; evidence baseline `c84266f`. This investigation does not expand the four-building pilot. Production `index.html`, facade designs, original assets, doors, rooms, collision, geography, renderer, lighting, postprocessing and cache ownership remain unchanged.

## Exact conditions and predefined experiment

Same MacBook Pro (MacBookPro18,3), Apple M1 Pro, 16 GB RAM, macOS 27.3 (26C5035r); same in-app Chromium 157 browser, browser context and test tab throughout. Browser reports 8 hardware threads and 16 GB device-memory class. Outer viewport 1280×900; game render 1280×720, DPR 1, full effect scale 1. Same original default shadows/material/postprocessing pipeline as the prior fixture. Test-only resolution-adaptation suppression is identical to the previous baseline/pilot experiment; no production renderer setting changes. Clear weather, frozen 13:00 environment, real first-person player/normal gameplay frames; NPC and vehicle flags remain disabled. Saves are isolated in a memory-only localStorage implementation, forwarding zero writes.

Original runtime is the exact Git-derived `9588f65:index.html` document, SHA256 `1845f1d0460f2a9bf21c0a22a0671c6f8c7920c40a09580dbd4aa59cc3a90513`. Pilot on and off use the identical `ddf0e81` document, SHA256 `5251f96bef52903e4b4894656fe6c853bb79066038e3ae2f969e41e47a133a41`, changing only the existing URL `facadePilot` switch. Each run has a fresh game document; all use `layout=geographic&policeTest=1&surfaceCache=off`. Browser/HTTP/GPU-driver caches are not forcibly cleared. No forced shader compile or GC. Browser document visibility is recorded, and all accepted runs must be visible.

The predeclared serial order balances position: round 1 original → on → off; round 2 off → on → original; round 3 on → original → off. A pilot attempt started before the fixture ready signal was discarded before any result was accepted; the test UI now disables its run button until ready. No measured result was discarded based on timing. A brief hardware inventory command overlapped early first-run setup/traversal; later target returns and subsequent sampling avoided that command. OS background load was not externally controlled. Visibility is recorded at run completion, not continuously traced.

Each run repeats the original **three laps**, with six stops per lap: the same four approved building frontages, north/source-road boundary `[1073.879, -2684.481]`, then Brickell return at `w436125650:0`. Placement candidates and collision checks are unchanged. Initial stream/placement plus 50 normal settling frames are timed separately. Every stop then records the original 300-frame window. Each Brickell return additionally waits a fixed 300 frames and records a separate 600-frame warm window. Both windows are reported without trimming; the longer window does not replace the original protocol for acceptance. Reported percentiles use nearest rank. The older 300-frame fixture indexed p95 at sorted index 285 (one rank above nearest-rank index 284); the analyzer additionally reproduces that exact legacy index from raw frames. Both methods identify the same failing target pair (+5.36%) and lead to the same hold decision. The primary sampling cadence is preserved within each stop; added warm-return dwell is a later-lap history limitation.

## Telemetry and interpretation limits

[Reproduction notes](validation/phase-2b-performance/README.md), [test-only observer](validation/phase-2b-performance/acceptance-probe.js), [result analyzer](validation/phase-2b-performance/analyze.py). All raw frame intervals, p50/p95/p99/max and CPU-submission p95 are retained. Resource counts, draw calls/triangles and heap estimates are captured after each window. Lightweight per-frame snapshots record shader-program, chunk, mapped-group, room/detail, texture and geometry-count changes. Stream wrappers forward identical calls/results and record completion timestamps; existing periodic stream calls are distinguished from count-changing work. Long tasks are observed when exposed.

Chromium does **not** expose GC entries in this environment. Heap drops are not classified as confirmed GC. Program-count changes are a shader-compilation proxy; stable counts cannot exclude driver compilation, GPU contention or deferred uploads. CPU submission is not GPU execution time. Static-server/local HTTP caches, compositor scheduling, thermals and operating-system background activity are not fully isolated. No GPU timer-query or tracing flags were introduced. Observer overhead applies to every condition; absolute measurements should not be compared as if this were an uninstrumented benchmark.

## Results

**Recommendation: HOLD formal performance acceptance; preserve the four-building pilot unchanged.** The original 88.1% lap-2 regression is not reproducible as a facade-specific effect. However, the strict 5% guard is not satisfied against both controls in every matched window. This is not an authorization to modify the renderer, cache or facade design, and not approval for expansion.

Nine fresh-document runs completed: 162 route stops, 27 Brickell returns, **64,800 sampled frame intervals**. [Machine-readable summary and full statistics](validation/phase-2b-performance/summary.json) links the experiment through run/round identifiers; the nine `round-N-CONDITION.json` files contain untrimmed frames, loading/stream events, per-frame count changes, heap samples and percentiles. [Browser results](validation/phase-2b-performance/results.html) provide a compact view. No completed run was omitted.

### Repeated lap-2 Brickell-return measurements

Each triple below is **p50 / p95 / p99 in milliseconds**, first for the original 300-frame window and then for the additional 600-frame warm window. These are separate samples, not pooled percentiles.

- Round 1, **original**: 16.7 / 33.4 / 34.3; additional warm 16.7 / 33.4 / 34.3.
- Round 1, **on**: 16.7 / 33.3 / 34.3; additional warm 16.7 / 33.4 / 34.1.
- Round 1, **off**: 16.7 / 33.3 / 34.2; additional warm 16.7 / 33.4 / 34.1.
- Round 2, **off**: 16.7 / 33.3 / 33.4; additional warm 16.7 / 33.4 / 34.3.
- Round 2, **on**: 16.7 / 17.0 / 33.4; additional warm 16.7 / 17.8 / 33.4.
- Round 2, **original**: 16.7 / 33.3 / 33.4; additional warm 16.7 / 33.4 / 33.8.
- Round 3, **on**: 16.7 / 17.7 / 33.4; additional warm 16.7 / 17.7 / 33.4.
- Round 3, **original**: 16.7 / 32.5 / 33.4; additional warm 16.7 / 32.8 / 33.4.
- Round 3, **off**: 16.7 / 16.8 / 17.2; additional warm 16.7 / 17.2 / 33.3.

All nine primary lap-2 medians are 16.7 ms. Across all three return laps, primary p95s are: round 1 original 33.3/33.4/33.3, on 33.3/33.3/33.4, off 33.3/33.3/33.4; round 2 original 33.3/33.3/33.3, on 17.2/17.0/17.7, off 33.4/33.3/33.4; round 3 original 17.7/32.5/32.7, on 17.5/17.7/17.7, off 16.8/16.8/17.6 ms. The longer windows and all p99/resource data remain in the summary/raw evidence.

### Proposed 5% guard

- **Versus original runtime:** all nine primary return pairs and all nine additional-warm pairs pass. Worst increase across those windows is approximately **0.31%**. The enabled pilot is frequently faster; this is evidence of variance, not proof that adding decoration improves performance.
- **Versus the identical pilot runtime switched off:** eight of nine primary return pairs pass. **Round 3, lap 2 fails: 17.7 versus 16.8 ms, +5.36%** (0.9 ms absolute). This is the exact target stop/lap but does not reproduce the prior 88.1% magnitude.
- Eight of nine additional-warm on/off pairs pass. **Round 3, lap 1 fails: 32.4 versus 17.1 ms, +89.47%.** In that same round/lap, the original runtime's warm p95 is 32.3 ms. Thus a near-2× on/off difference appears in another window, but the undecorated original exhibits essentially the same slow result. It is not isolated to the facade implementation.
- No guard was relaxed, no outlier removed and no longer sample substituted to turn a failing primary sample into a pass. Under strict every-pair acceptance against both controls, **the 5% guard does not pass**.

### Loading, shader and room-streaming separation

All **54 Brickell-return sample windows** show zero changes in observed shader-program, chunk, mapped-group, room/detail, geometry and texture counts. Counts can be stable despite deferred GPU work; these observations exclude observed count-changing room/chunk work, not every possible upload or driver operation. Periodic `streamBrickell` calls continue in warm windows and their completion records remain in raw data. Loading/placement and its 50 normal settling frames are separately timestamped, including before/after counts and long tasks. They are not folded into warm percentiles.

Only one return-window main-thread long task was observed: round 1 original, lap 2, primary window; none in the other 53 return windows. No GC entries are observable. The round-3 warm on/off outlier has no observed long task or count change. The records therefore do not support assigning that outlier to visible room construction or newly registered shader programs. They also cannot identify compositor/GPU scheduling, hidden driver work or GC as its definitive cause.

Program totals vary across sessions: original 79–80, enabled 75–80 and disabled 75–80. Round 2 lap-2 on and off both have 75 programs, yet warm p95 differs (17.8 versus 33.4 ms). Merely extending the warm-up does not eliminate frame-pacing variance: the original also changes between 17.7 and 32–33 ms across windows/sessions.

### Resource and submission cost

At measured returns, original draw calls are 1,951 and triangles 415,086. Enabled counts are 1,961–1,962 calls and 415,408–415,416 triangles; disabled counts are 1,950–1,951 and 415,078–415,086, reflecting small existing frame-state variation. These are whole-frame submission counts, not claims that every call difference belongs to a decoration.

Unique geometry-buffer bytes are stable at **364,372,768** for original/off and **364,375,056** for on: precisely **2,288 additional bytes**. Textures are 281 original/off and 285 on. Every enabled sample reports four attached roots, zero duplicate roots, 27 boxes, 12 drawable objects, 2,288 owned buffer bytes and four owned textures; every disabled sample reports zero facade roots/resources. No repeated-lap decoration growth was found. Original shared resources are unchanged.

Lap-2 CPU-submission p95 ranges: original primary 10.3–13.7 ms, enabled 9.7–12.3 ms, off 10.0–11.5 ms; additional warm original 10.3–12.8, enabled 9.7–12.1, off 10.1–11.9 ms. These overlap, and the enabled-minus-off sign/magnitude is not consistent between rounds. They do not establish a repeatable facade-specific CPU penalty or measure GPU cost.

Return heap estimates range approximately 0.988–1.482 GB original, 0.990–1.275 GB on and 0.991–1.263 GB off. No forced collection was performed. These whole-document estimates cannot certify a heap plateau, retained-context cleanup or exact GPU memory. The known facade allocation is bounded; global Phase 1D/Phase 12 memory dependencies remain open.

## Causal finding and remaining dependencies

**The prior 88.1% lap-2 regression is not reproduced as an enabled-facade-specific effect.** Original and off sessions also produce 32–33 ms p95, while enabled sessions sometimes produce 17–18 ms. Reversing order does not yield a repeatable enabled slowdown. Stable observed return resources, absence of observed warm construction events and inconsistent CPU results weigh against a large deterministic rendering regression caused by the four passive designs.

This is evidence **against attribution**, not proof of zero facade overhead. Round 3's 0.9 ms target-pair excess and separate warm-window outlier prevent formal strict acceptance. Session scheduling, GPU/driver/compilation state, GC and prior WebGL-context lifetime remain unresolved. The added warm dwell means later-lap scheduling history differs from the older single-window fixture even though route, placement, initial settling and primary sampling are preserved. The old run's thermal/background/driver history cannot be recreated exactly.

The smallest next investigation is a **read-only browser/OS trace** of matched original/on/off target windows, including GPU/compositor scheduling, JS long tasks/GC and upload/compilation activity, with explicit context-retirement and thermal/background controls. Do not speculate that geometry eviction, global material edits, quality reduction or facade redesign will fix the variance. No reproducible facade-specific defect has been identified, so no correction is proposed for implementation.

## Preservation, checks and disposition

Only this report and non-production validation files were added. Production source SHA256s are verified per run and remain identical to the approved baseline/pilot documents. No new gameplay or architecture batch started. Existing rollback remains `?layout=geographic&facadePilot=off`; legacy and surface-cache rollbacks remain unchanged. No browser save was reset or migrated.

No implementation change required a new geographic-suite run; the prior 23-check result remains associated with the unchanged runtime. The pilot preservation/ownership regression was rerun after collection ([validation log](validation/phase-2b-performance/validation.txt)), and the new read-only analyzer validates all nine source hashes, profile toggles, save isolation, matched quality, 162 sample sizes and owner counts. Formal performance acceptance is **held**, while the existing pilot remains intact and reversible. Further rollout requires separate approval.
