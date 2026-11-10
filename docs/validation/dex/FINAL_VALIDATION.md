# Dex final validation

Implementation commit: `5e6c2a8` (parent/protected prior runtime `4e4f6d1`).

- 18/18 character, imported-player, creator, lighting, membership, deletion, placement, pedestrian controller/scheduler and uploaded-crew checks passed. See `character-regressions.log`.
- 23/23 geographic checks passed against the explicit new-asset preservation baseline `5e6c2a8`. No validator rules were weakened. See `geographic-regressions.log`.
- Final save-isolated gameplay evidence matches the SHA-256 of the integrated `index.html`: 26 checkpoints, two complete B,A,B routes, player blocking, streaming recovery including occupied hidden position, three cleanup/recreate cycles, day/night transitions and source denial. Outer storage remained unchanged.
- Normal creator UI verifies uploaded model preview, Rogue/No group locked, independent class selection and successful Save. The screenshot uses Shooter selected only in isolated QA, not a production default/save change.
- Local server returned HTTP 200 at `http://127.0.0.1:8007/?layout=geographic`. QA tab and auxiliary server were closed after testing; the main server remains available.
- JavaScript syntax, Python compilation and Git whitespace checks passed. Python compilation used a temporary cache directory.

Rollback: revert this evidence-only commit first, then `5e6c2a8`. Keep all unrelated earlier crew/geography work and browser saves. No new global population or performance acceptance is implied; see `docs/DEX_ROGUE.md` for roaming and measurement limits.
