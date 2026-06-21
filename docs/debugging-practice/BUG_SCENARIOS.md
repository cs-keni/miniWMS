# Bug Scenarios — SEALED

**DO NOT OPEN until AFTER your cold-read of each branch.**

Open only after: you've diagnosed the bug, written your hypothesis, and confirmed the fix.
Compare your hypothesis to the intended bug below. Note any divergence in your log.

---

## practice/alpha — Category: Compile-time

**File:** `MiniWMS.Application/Interfaces/IInventoryOperationsService.cs`

**Bug:** `ReceiveAsync` was renamed to `ReceiveInventoryAsync` in the interface, but the implementation (`InventoryOperationsService.cs`) still declares `ReceiveAsync` and the controller still calls `_ops.ReceiveAsync(req)`. The interface contract no longer matches either.

**Symptom:** `dotnet build` fails. Two CS errors:
1. `CS0535` — `InventoryOperationsService` does not implement `ReceiveInventoryAsync`
2. `CS1061` — `IInventoryOperationsService` has no method `ReceiveAsync`

**Fix:** Rename back to `ReceiveAsync` in the interface (one character change in one file).

**Regression test to add:** `dotnet build` success is sufficient. Optionally assert `AppStartsClean_NoDiErrors` still passes.

---

## practice/beta — Category: DI startup

**File:** `MiniWMS.Infrastructure/Services/InventoryOperationsService.cs` + Program.cs (omission)

**Bug:** `ILocationValidator` was added as a constructor dependency of `InventoryOperationsService`, and `LocationValidator` was implemented, but the DI registration (`builder.Services.AddScoped<ILocationValidator, LocationValidator>()`) was never added to `Program.cs`.

**Symptom:** `dotnet build` succeeds. First HTTP request to any inventory endpoint (`/api/inventory/receive`, `/api/inventory/move`, `/api/inventory/adjust`) throws:
```
System.InvalidOperationException: Unable to resolve service for type
'MiniWMS.Application.Interfaces.ILocationValidator' while attempting to
activate 'MiniWMS.Infrastructure.Services.InventoryOperationsService'.
```

**Fix:** Add `builder.Services.AddScoped<ILocationValidator, LocationValidator>();` to `Program.cs` before `var app = builder.Build()`.

**Regression test to add:** `AppStartsClean_NoDiErrors` — this test boots the app and accesses `.Server`, which triggers DI validation and will catch this bug.

---

## practice/gamma — Category: Runtime logic

**File:** `MiniWMS.Infrastructure/Services/InventoryOperationsService.cs` → `MoveAsync`

**Bug:** Source and destination balance updates are swapped. Source is *incremented* and destination is *decremented* instead of the correct opposite.

**Changed lines:**
- `source.QuantityOnHand += req.Quantity` (was `-=`)
- `dest.QuantityOnHand -= req.Quantity` (was `+=`)

**Symptom:** `dotnet build` succeeds. `dotnet test` may pass if tests don't explicitly assert both balances. But calling `POST /api/inventory/move` and then querying balances shows inventory *growing* at the source and *shrinking* at the destination — the opposite of what a move should do.

**Fix:** Swap back: `source.QuantityOnHand -= req.Quantity`, `dest.QuantityOnHand += req.Quantity`.

**Regression test to add:** `Move_UpdatesBothBalancesAtomically` already covers this — it explicitly asserts source decremented AND dest incremented. Add it if it was failing; verify it passes after fix.

---

## practice/epsilon — Category: Runtime logic (idempotency)

**File:** `MiniWMS.Infrastructure/Services/InventoryOperationsService.cs` → `ReceiveAsync`

**Bug:** The OperationId pre-check was removed from `ReceiveAsync`. The early-return guard that prevents duplicate processing is gone:
```csharp
// REMOVED:
if (await _db.InventoryMovements.AnyAsync(m => m.OperationId == req.OperationId))
    return new OperationResult(false, 409, ...);
```

**Symptom:** `dotnet build` succeeds. In the InMemory test environment (which does NOT enforce unique constraints), sending the same `ReceiveAsync` request twice creates two `InventoryMovement` rows and double-increments `QuantityOnHand`. Against real Postgres, the unique index on `operation_id` eventually catches it via `DbUpdateException`, but the balance was already mutated in memory before the constraint fires.

**Fix:** Restore the 3-line idempotency pre-check at the top of `ReceiveAsync`, before `BeginTransactionAsync`.

**Regression test to add:** `ReceiveAsync_DuplicateOperationId_CreatesExactlyOneMovement` — asserts second call returns 409 and DB has exactly 1 movement row.

---

## practice/zeta — Category: Runtime logic (wrong filter)

**File:** `MiniWMS.Infrastructure/Services/InventoryService.cs` → `GetByItemAsync`

**Bug:** The LINQ filter uses the wrong property:
```csharp
// BUG:
.Where(b => b.LocationId == itemId)
// CORRECT:
.Where(b => b.ItemId == itemId)
```

**Symptom:** `dotnet build` succeeds (no type error — both are `Guid`). `GET /api/inventory/items/{itemId}/balances` returns an empty array for any itemId (because no balance has `LocationId == itemId` — those are different Guids from a different ID space). Or in pathological cases, returns balances for the wrong item entirely.

**Fix:** Change `b.LocationId` back to `b.ItemId`.

**Regression test to add:** `GetByItem_ReturnsBalancesForCorrectDimension` — seeds two items, asserts only item1 balances are returned for item1's ID.

---

## practice/eta — Category: Silent rollback (hardest)

**File:** `MiniWMS.Infrastructure/Services/InventoryOperationsService.cs` → `MoveAsync`

**Bug:** `await tx.CommitAsync()` was removed. The transaction is opened but never committed. When the `DbContext` is disposed at the end of the request scope, the transaction rolls back silently.

**Symptom:** `dotnet build` succeeds. `dotnet test` passes for most tests (InMemory ignores transactions). `POST /api/inventory/move` returns HTTP 200 with correct-looking JSON. But a subsequent `GET /api/inventory/items/{id}/balances` shows unchanged quantities — the move never persisted. No exception, no error log, no 5xx. Pure silent data loss.

**Clue trail:**
1. HTTP 200 ✓
2. Response body shows correct source/dest values ✓ (in-memory state was correct)
3. Re-query balances → unchanged (DB never saw the commit)
4. Search for `CommitAsync` in the file — only 2 calls (`ReceiveAsync` and `AdjustAsync`). `MoveAsync` has none.

**Fix:** Add `await tx.CommitAsync();` after `await _db.SaveChangesAsync();` in `MoveAsync`.

**Regression test to add:** `MoveAsync_CommitsPersistToDb` — performs a move, then re-reads balances using a *fresh* `DbContext` scope (not the same one) and asserts they changed. This test specifically catches the missing commit.

---

## Cold-Trace Drill (for practice/beta)

Before starting `practice/beta`, run `dotnet run --project MiniWMS.Api` on that branch and hit any inventory endpoint. Capture the stack trace. Then diagnose the trace *before* opening any file.

Target: < 60 seconds to say:
- "Unable to resolve service → missing DI registration"
- "File to check: `Program.cs`"
- "Fix: add `AddScoped<ILocationValidator, LocationValidator>()`"
