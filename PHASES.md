# MiniWMS — Implementation Phases

**Interview date:** June 24, 2026 (4 days)
**Plan doc:** `~/.gstack/projects/miniWMS/ceo-plans/2026-06-20-miniwms-interview-prep.md`
**Design doc:** `~/.gstack/projects/miniWMS/keni-unknown-design-20260620-121510.md`
**Status:** Planning APPROVED — ready to implement

---

## Phase 0 — Repo Setup
*Target: ~2 hours. Complete before end of Day 1.*

- [x] `git init` in `/mnt/c/dev/miniWMS`
- [x] `dotnet new sln -n MiniWMS`
- [x] `dotnet new webapi -n MiniWMS.Api --no-openapi`
- [x] `dotnet new classlib -n MiniWMS.Application`
- [x] `dotnet new classlib -n MiniWMS.Domain`
- [x] `dotnet new classlib -n MiniWMS.Infrastructure`
- [x] `dotnet new xunit -n MiniWMS.Tests`
- [x] Add all projects to solution (`dotnet sln add`)
- [x] Add project references (Api→Application→Domain; Infrastructure→Domain+Application; Api→Infrastructure; Tests→all)
- [x] Add NuGet packages: Npgsql 8.0.11, EFCore.NamingConventions 8.0.3, EFCore.Design 8.0.16, Mvc.Testing 8.0.16, JwtBearer 8.0.16, Swashbuckle 6.9.0
- [x] `dotnet tool install -g dotnet-ef` (8.0.28)
- [x] Add `*.db` to `.gitignore`
- [x] Create `Application/ApiErrors.cs` (Conflict/NotFound/Validation)
- [x] In `Program.cs`: `InvalidModelStateResponseFactory` → 422
- [x] Add `GET /health` endpoint returning `{ status: "ok" }`
- [x] Add Swagger with Bearer security definition
- [x] `dotnet build` — 0 warnings, 0 errors
- [x] `dotnet test` — 1/1 passed
- [ ] Add README skeleton (2 paragraphs — what it is, why built)
- [x] First commit: "chore: scaffold 4-project solution" (039501d)

---

## Phase 1 — Core Domain + CRUD Endpoints
*Target: ~3 hours. Complete before end of Day 1 / early Day 2.*

### Entities (Domain layer, FK-only — no navigation properties)

- [x] `Item` — Id, Sku, Name, Barcode, IsActive, CreatedAt, UpdatedAt; `[MaxLength(255)]` on all strings
- [x] `Warehouse` — Id, Code, Name, CreatedAt, UpdatedAt; `[MaxLength(255)]` on strings
- [x] `Location` — Id, WarehouseId (FK only), Code, Zone, Aisle, Shelf, Bin, IsPickable, CreatedAt, UpdatedAt; `[MaxLength(255)]` on strings
- [x] `InventoryBalance` — Id, ItemId (FK only), LocationId (FK only), QuantityOnHand, QuantityReserved (always 0 in Phases 0-4 — not a bug), ConcurrencyToken (Guid)
- [x] `InventoryMovement` — Id, OperationId, ItemId (FK), FromLocationId (FK, nullable), ToLocationId (FK, nullable), Quantity, MovementType (enum), Reason, CreatedAt, CreatedBy, Notes; `[MaxLength(255)]` on strings
- [x] `MovementType` enum — Receive, Move, Adjust, Pick, Pack, Ship, CycleCountCorrection

### DbContext (Infrastructure layer)

- [x] `MiniWmsDbContext` : `DbContext`
- [x] `DbSet<Item>`, `DbSet<Warehouse>`, `DbSet<Location>`, `DbSet<InventoryBalance>`, `DbSet<InventoryMovement>`
- [x] In `OnModelCreating`: all unique indexes + ConcurrencyToken + Barcode unique
- [x] Connection string in `appsettings.json`: Supabase Postgres placeholder
- [x] Register `MiniWmsDbContext` in `Program.cs` with `UseNpgsql` + `UseSnakeCaseNamingConvention()`
- [x] Supabase JWT validation in `Program.cs`
- [ ] Run `dotnet ef migrations add InitialCreate --project MiniWMS.Infrastructure --startup-project MiniWMS.Api` *(needs live DB)*
- [ ] Run `dotnet ef database update --project MiniWMS.Infrastructure --startup-project MiniWMS.Api` *(needs live DB)*

### Service Layer (Application layer, Pattern D — DbContext direct)

- [x] `IInventoryService` interface with: `GetByItemAsync`, `GetByLocationAsync`
- [x] `InventoryService(MiniWmsDbContext db)` implementation (no repository abstraction)
- [x] Register in DI: `builder.Services.AddScoped<IInventoryService, InventoryService>()`

### API Endpoints (Api layer)

- [x] `ItemsController` — POST /api/items, GET /api/items, GET /api/items/{id}, GET /api/items/by-sku/{sku}, GET /api/items/by-barcode/{barcode}
- [x] `WarehousesController` — POST /api/warehouses, GET /api/warehouses
- [x] `LocationsController` — POST /api/locations, GET /api/locations, GET /api/warehouses/{warehouseId}/locations
- [x] `InventoryController` — GET /api/inventory/items/{itemId}/balances, GET /api/inventory/locations/{locationId}/balances

### Seed Data

- [x] `SeedData.cs` in Infrastructure: 3 items (SKU-WIDGET-A/B, SKU-GADGET-X), 2 warehouses (WH-EAST/WEST), 3 locations, 6 inventory balance records; deterministic GUIDs for demo.http
- [x] Wire into `Program.cs` (dev mode + empty DB only)
- [ ] Verify seed runs: `dotnet run` → seed logs IDs → update `docs/demo.http` with real IDs *(after DB connected)*

### INTERVIEW_NOTES.md

- [ ] Start `docs/INTERVIEW_NOTES.md` — fill Phase 1 section (15 min max)
- [x] `dotnet build` — 0 warnings, 0 errors
- [x] `dotnet test` — 1/1 passed
- [x] Commit: "feat: Phase 1 - core domain, migrations, CRUD endpoints"

---

## Phase 2 — Inventory Operations + Transactions + Idempotency
*Target: ~3-4 hours. Complete by end of Day 2.*

### Service Methods

- [ ] `ReceiveAsync(ReceiveRequest)` — receives inventory at a location
  - Idempotency: `if (await db.InventoryMovements.AnyAsync(m => m.OperationId == req.OperationId)) return 409` (pre-check, not just constraint-catch)
  - Upsert InventoryBalance (create if not exists, increment if exists)
  - Set `balance.ConcurrencyToken = Guid.NewGuid()` before every SaveChanges
  - Create InventoryMovement audit record
  - Wrap in `await using var tx = await db.Database.BeginTransactionAsync()`
  - `await tx.CommitAsync()` before return
  - Catch `DbUpdateConcurrencyException` → 409 (CONCURRENCY_CONFLICT)
  - Catch `DbUpdateException when UNIQUE` → 409 (ALREADY_PROCESSED or BALANCE_CONFLICT)

- [ ] `MoveAsync(MoveRequest)` — moves inventory between locations
  - Same idempotency pre-check pattern
  - Insufficient inventory → 409 (INSUFFICIENT_INVENTORY)
  - Decrement source balance, increment destination balance — in that order, both in same transaction
  - Commit inside try block — NOT in finally, NOT after `using` scope

- [ ] `AdjustAsync(AdjustRequest)` — positive or negative adjustment

### Endpoints

- [ ] `POST /api/inventory/receive`
- [ ] `POST /api/inventory/move`
- [ ] `POST /api/inventory/adjust`

### Tests (MiniWMS.Tests)

- [ ] `AppStartsClean_NoDiErrors` — boots WebApplicationFactory, accesses `.Server`; surfaces missing DI registrations immediately
- [ ] `Move_UpdatesBothBalancesAtomically` — POST move; assert source decremented AND destination incremented; assert exactly 1 InventoryMovement row
- [ ] `MoveAsync_CommitsPersistToDb` — POST move; re-read balances via **fresh DbContext instance**; assert DB state changed (not just in-memory). This catches missing `CommitAsync`.
- [ ] `ReceiveAsync_DuplicateOperationId_CreatesExactlyOneMovement` — POST receive twice with same OperationId → second returns 409; assert exactly 1 InventoryMovement in DB
- [ ] `GetByItem_ReturnsBalancesForCorrectDimension` — seed two items; GET /api/inventory/items/{item1Id}/balances → assert only item1 balances returned
- [ ] `[OPTIONAL — CUT FIRST]` Concurrent race test: two simultaneous ReceiveAsync on same item+location → assert one 200, one 409

### Docs

- [ ] Update `docs/INTERVIEW_NOTES.md` — Phase 2 entry (15 min max)
- [ ] `dotnet build` — green
- [ ] `dotnet test` — all 5 tests green
- [ ] Commit: "feat: Phase 2 - inventory receive/move/adjust, idempotency, tests"

---

## Phase 3 — Orders + Picking
*Target: ~4 hours.*

---

## Phase 4 — Bug Debugging Practice
*Target: ~4 hours over Days 3-4 (one branch per ~30-40 min session).*

### Setup (Claude Code creates the branches)

- [ ] Instruct Claude Code to create 6 branches from `main` using the bug specs in the CEO plan
- [ ] Confirm: `practice/alpha`, `practice/beta`, `practice/gamma`, `practice/epsilon`, `practice/zeta`, `practice/eta`
- [ ] Claude Code creates `docs/debugging-practice/BUG_SCENARIOS.md` (sealed — do NOT open until after each cold-read)

### Cold-Read Sessions (6 total)

**Rules per session:**
- Close all IDE tabs before starting
- Navigate using ONLY: `dotnet build` output, `grep`, file tree
- Start stopwatch when you open the branch; stop when fix confirmed + regression test added
- Log: `[branch] | hypothesis: Xm | fix confirmed: Ym | regression test: Zm`
- THEN open BUG_SCENARIOS.md and compare hypothesis to intended bug

- [ ] Cold-read `practice/alpha` | target: ≤ 4 min
- [ ] Cold-read `practice/beta` — after reading the trace in TRACES.md first (see below) | target: ≤ 4 min
- [ ] Cold-read `practice/gamma` | target: ≤ 8 min
- [ ] Cold-read `practice/epsilon` | target: ≤ 8 min
- [ ] Cold-read `practice/zeta` | target: ≤ 8 min
- [ ] Cold-read `practice/eta` — silent rollback; hardest | target: ≤ 15 min

### Cold-Trace Drill (before practice/beta)

- [ ] Create `docs/debugging-practice/TRACES.md` — paste the real `InvalidOperationException` stack trace from practice/beta, scrub the type name
- [ ] Diagnose the trace cold (type diagnosis + file + fix) BEFORE opening any file
- [ ] Target: < 60 seconds to name the error pattern ("Unable to resolve service for type → missing DI registration → Program.cs")

### Phase 4 Completion Criterion

Phase 4 complete when:
- [ ] All 6 branches cold-read
- [ ] All 6 time logs filled in
- [ ] All 6 regression tests added
- [ ] At least 4 branches finished in ≤ 10 min
- [ ] practice/eta diagnosed in ≤ 15 min

---

## Phase 5 — Polish + Interview Prep
*Target: ~2 hours on Day 4 (day of interview is June 24 — Day 4 after June 20).*

- [ ] `[OPTIONAL — CUT FIRST IF TIME]` Serilog JSON console sink + X-Request-Id middleware
- [ ] Finalize `docs/INTERVIEW_NOTES.md` — fill any missing Q&A entries
- [ ] Write `docs/demo.http` — 8-10 requests: receive → query → move → query → verify audit trail
- [ ] Verify seed data IDs match `demo.http` hardcoded IDs
- [x] PostgreSQL (Supabase) is used from Phase 0 — no swap needed here
- [ ] GitHub Actions CI (`dotnet build + test`) — optional
- [ ] Final `dotnet build` — green
- [ ] Final `dotnet test` — all green
- [ ] README complete (architecture diagram, how to run, example API calls)

---

## Reserved Talking Points (for interview)

1. **Event sourcing readiness** — InventoryBalance is a projection of InventoryMovement events
2. **Dependency inversion** — SQLite → PostgreSQL swap touches only Infrastructure
3. **OperationId as distributed systems pattern** — same as AWS SQS dedup IDs, Stripe idempotency keys
4. **ConcurrencyToken vs. row locking** — optimistic vs. pessimistic; 409-on-conflict vs. serialized ops
5. **DbUpdateException vs. DbUpdateConcurrencyException** — two different failure modes, both → 409

---

## Day-3 Checkpoint

If Phase 1 isn't fully green by Day 3 (June 23):
1. Stop. Assess.
2. Fallback: `dotnet new clean-arch` (ardalis/CleanArchitecture template)
3. Add MiniWMS entities to Domain layer manually
4. Skip to Phase 4 bug branches on that codebase

---

*Generated by /plan-eng-review on 2026-06-20*
