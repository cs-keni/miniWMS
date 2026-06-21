# Current Task

**Updated:** 2026-06-21
**Status:** Phase 5 complete — interview on June 24

## All phases complete

- Phase 0: Scaffold, health, Swagger, JWT, CORS, seed data
- Phase 1: Entities, CRUD endpoints
- Phase 2: Inventory ops, idempotency, concurrency, 5 tests
- Phase 3: Orders, pick tickets, picking workflow
- Phase 4: 6 bug practice branches + BUG_SCENARIOS.md
- Phase 5: INTERVIEW_NOTES.md, demo.http, README

## Before the interview (June 24)

1. Do cold-trace drill (`docs/debugging-practice/TRACES.md`) — target < 60s
2. Cold-read all 6 practice branches — do NOT open BUG_SCENARIOS.md until after each
3. Review `docs/INTERVIEW_NOTES.md` — especially idempotency, ConcurrencyToken, transaction pattern, clean architecture talking points
4. Run `dotnet run --project MiniWMS.Api` and walk through `docs/demo.http` once
5. Final `dotnet test` — confirm all green
