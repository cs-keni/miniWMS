# Engineering Log

## 2026-06-21

### Phase 3 — Orders + Picking

**What changed:**
- Added 4 domain entities: `Order`, `OrderLine`, `PickTicket`, `PickTicketLine` with status enums
- Added `IPickingService` + `PickingService` implementing full order-to-pick workflow
- Added `OrdersController` (5 endpoints) and `PickTicketsController` (4 endpoints)
- Updated `MiniWmsDbContext` with 4 new DbSets and unique indexes
- Registered `IPickingService` in DI in `Program.cs`
- Generated EF migration `20260621054700_Phase3OrdersAndPicking`
- Applied migration to Supabase via `phase3.sql` (manual SQL editor — WSL2 IPv6 constraint)

**Why:**
Phase 3 completes the warehouse operations loop: receive inventory → create order → generate pick ticket → scan-confirm picks → complete ticket. This is the core WMS differentiator that shows business domain understanding in the interview.

**Tests:** 5/5 passing (Phase 2 regression tests all green)

**Commit:** (pending — see next entry after apply)

---

### Phase 5 — Polish

- `docs/INTERVIEW_NOTES.md` — 15 Q&A with file:line references covering architecture, EF Core patterns, idempotency, concurrency, picking, API design, testing, event sourcing
- `docs/demo.http` — 16-step golden path: health → receive → move → order → pick ticket → scan × 2 → complete → idempotency 409 demo
- `README.md` — architecture diagram, endpoints table, how to run, test coverage, config

### Phase 4 — Bug branches

Created 6 practice branches from main, each with exactly one planted bug:
- `practice/alpha` — interface method renamed, impl/controller not updated (compile error)
- `practice/beta` — ILocationValidator added to constructor, DI registration omitted (startup crash)
- `practice/gamma` — source/dest `+=`/`-=` swapped in MoveAsync (silent logic inversion)
- `practice/epsilon` — OperationId AnyAsync pre-check removed from ReceiveAsync (idempotency broken in InMemory)
- `practice/zeta` — `b.ItemId` changed to `b.LocationId` in GetByItemAsync (wrong filter dimension)
- `practice/eta` — `await tx.CommitAsync()` removed from MoveAsync (silent rollback, returns 200 but nothing persists)

Created `docs/debugging-practice/BUG_SCENARIOS.md` (sealed) and `docs/debugging-practice/TRACES.md` for cold-trace drill.

## 2026-06-20

### Phases 0, 1, 2 complete

- Phase 0: 4-project clean architecture scaffold, Supabase Postgres, JWT auth, CORS, Swagger
- Phase 1: Item/Warehouse/Location/InventoryBalance/InventoryMovement entities, CRUD endpoints, seed data
- Phase 2: InventoryOperationsService (receive/move/adjust), idempotency pattern, optimistic concurrency, 5 integration tests
- Migration `20260621052707_InitialCreate` applied to Supabase via SQL editor (IPv6 WSL2 workaround)

**Key decisions:**
- Pattern D: DbContext injected directly into services (no repository layer)
- FK-only entities: no navigation properties (circular reference risk)
- UseSnakeCaseNamingConvention: required for Supabase Realtime WAL matching
- InMemory provider for tests with TransactionIgnoredWarning suppressed
- Unique DB name per TestWebAppFactory instance for test isolation
