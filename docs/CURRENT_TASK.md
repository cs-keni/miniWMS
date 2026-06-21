# Current Task

**Updated:** 2026-06-21
**Status:** Waiting on user

## Active: Apply Phase 3 migration to Supabase

Phase 3 code is complete and building. Migration SQL is in `phase3.sql` at the project root.

**Action needed from Kenny:**
1. Open Supabase SQL Editor
2. Paste contents of `phase3.sql` and run
3. Confirm success
4. Delete `phase3.sql` from the project root

After that: commit Phase 3 and move to Phase 4 (bug branches).

## Up next: Phase 4 — Bug Debugging Practice

Create 6 practice branches from main with planted bugs:
- `practice/alpha` — wrong status code (404 vs 409)
- `practice/beta` — missing DI registration
- `practice/gamma` — off-by-one in quantity check
- `practice/epsilon` — wrong movement type recorded
- `practice/zeta` — missing SaveChanges call
- `practice/eta` — missing CommitAsync (silent rollback)

Then create `docs/debugging-practice/BUG_SCENARIOS.md` (sealed).
