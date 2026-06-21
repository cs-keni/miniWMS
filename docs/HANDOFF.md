# Handoff

**Last updated:** 2026-06-21
**Active branch:** main
**Current phase:** Phase 3 complete — next is Phase 4 (bug branches)

## What just shipped

Phase 3 — Orders + Picking is implemented and built green. Migration has been generated (`20260621054700_Phase3OrdersAndPicking`) and needs to be applied to Supabase (see `phase3.sql` in project root — delete after applying).

## Architecture summary

```
MiniWMS.Api             → Controllers, Program.cs, appsettings.json
MiniWMS.Application     → Interfaces (IInventoryService, IInventoryOperationsService, IPickingService), ApiErrors, DTOs/records
MiniWMS.Domain          → Entities (no navigation properties), enums
MiniWMS.Infrastructure  → MiniWmsDbContext, Services (InventoryService, InventoryOperationsService, PickingService), Migrations, SeedData
MiniWMS.Tests           → WebApplicationFactory-based integration tests (InMemory DB)
```

## Service ownership

| Service | Interface | Location |
|---|---|---|
| InventoryService | IInventoryService | Infrastructure/Services |
| InventoryOperationsService | IInventoryOperationsService | Infrastructure/Services |
| PickingService | IPickingService | Infrastructure/Services |

## Key patterns (do not change without discussion)

- **Pattern D**: DbContext injected directly — no repository abstraction
- **FK-only entities**: No navigation properties on any entity
- **Idempotency**: AnyAsync(OperationId) pre-check BEFORE any mutation
- **Concurrency**: ConcurrencyToken = Guid.NewGuid() set before every SaveChanges on InventoryBalance
- **Transactions**: `await using var tx = BeginTransactionAsync()` + CommitAsync in try block
- **Error shape**: `{ error, code, details }` via ApiErrors static factory
- **422 validation**: InvalidModelStateResponseFactory in Program.cs
- **Test isolation**: Unique DB name per TestWebAppFactory instance; DbScope wrapper holds scope + db reference

## Pending before Phase 4

1. Apply `phase3.sql` to Supabase SQL Editor
2. Delete `phase3.sql` from project root
3. Commit Phase 3 code

## Phase 4 plan

Create 6 bug practice branches from main:
- `practice/alpha` through `practice/eta` (see CEO plan for bug specs)
- Create `docs/debugging-practice/BUG_SCENARIOS.md` with sealed bug descriptions
- Kenny cold-reads each branch; targets: alpha/beta ≤4min, gamma/epsilon/zeta ≤8min, eta ≤15min
