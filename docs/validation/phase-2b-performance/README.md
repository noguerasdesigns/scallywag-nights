# Phase 2B performance acceptance fixture

The production source is unchanged. `viewer.html` derives from the prior Phase 2B viewer and loads that same save-isolated probe plus `acceptance-probe.js`. Original: `../phase-2b/.baseline.html` generated with `git show 9588f65:index.html`. Pilot: current unchanged `index.html` from `ddf0e81` (SHA verified in each result). All sessions use `cache=off`.

Predeclared serial order, fresh child game document per condition, same browser tab/context:

1. original → pilot on → pilot off
2. pilot off → pilot on → original
3. pilot on → original → pilot off

Each run repeats the prior six-stop, three-lap route. Initial placement includes the original 50 normal gameplay settling frames; its timings and stream events are recorded separately. All stops sample the same original 300 warmed frame intervals. Each Brickell return then has an additional fixed 300-frame settle and 600-frame steady window. No outlier samples are trimmed. Report both windows; do not substitute the longer window to erase a failing original-window guard.

Telemetry records p50/p95/p99/max, all frame intervals, CPU-submission p95, room/detail/chunk/program/resource changes per frame, completed stream operations, long tasks, sampled JS heap and GC entries only if the browser exposes them. Program-count changes are a compilation proxy, not a GPU shader timer. Heap drops do not prove GC. Resource enumeration occurs after each sample window; identical observer/state polling overhead applies to every condition. Stream wrapper forwards the same arguments/result and records completion only. No forced GC, renderer warm-up calls, GPU timing flags, quality edits, global cache clearing, collision changes or persistent writes.

Run `python3 docs/validation/phase-2b-performance/analyze.py` to validate evidence and derive `summary.json`. Complete all nine runs before deciding acceptance. Browser result JSON is copied directly from the visible result field; source document and fixture metadata are retained.
