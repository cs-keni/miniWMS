# Current Task

**Updated:** 2026-06-21
**Status:** Phase 4 ready — cold-read sessions

## Active: Bug Debugging Practice

All 6 practice branches are live on remote. `BUG_SCENARIOS.md` is sealed.

**Cold-read rules:**
1. Close all IDE tabs before starting each branch
2. Navigate using ONLY: `dotnet build` output, `grep`, file tree — no IntelliSense
3. Start stopwatch when you open the branch; stop when fix confirmed + regression test added
4. Log: `[branch] | hypothesis: Xm | fix confirmed: Ym | regression test: Zm`
5. THEN open `docs/debugging-practice/BUG_SCENARIOS.md` to compare

**Session order (recommended):**
1. Do cold-trace drill first (Trace 01 in `TRACES.md`) — target < 60s
2. `practice/alpha` — compile error, target ≤ 4 min
3. `practice/beta` — DI startup, target ≤ 4 min
4. `practice/gamma` — logic swap, target ≤ 8 min
5. `practice/epsilon` — missing idempotency, target ≤ 8 min
6. `practice/zeta` — wrong filter, target ≤ 8 min
7. `practice/eta` — silent rollback (hardest), target ≤ 15 min

## Up next: Phase 5 — Polish

- `docs/INTERVIEW_NOTES.md` — 10-15 Q&A with file:line references
- `docs/demo.http` — 8-10 requests: receive → move → query → pick workflow
- Final `dotnet build` + `dotnet test` green check
- README complete
