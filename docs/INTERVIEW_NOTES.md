# Interview Notes — MiniWMS

Q&A bank for the HOJ Innovations / WarehouseOS interview. Each answer references the exact file and line where the concept lives in this codebase.

---

## Architecture

**Q: Walk me through your project structure.**

A: Four projects following clean architecture. Dependency rule: Domain knows nothing; Application knows Domain only; Infrastructure implements Application interfaces and knows both; Api wires DI and knows everything but owns no business logic.

```
MiniWMS.Domain          → Entities, enums. Pure C#, zero dependencies.
MiniWMS.Application     → Service interfaces, DTOs, ApiErrors. No EF, no HTTP.
MiniWMS.Infrastructure  → DbContext, EF migrations, service implementations, seed data.
MiniWMS.Api             → Controllers, Program.cs, Swagger config, JWT/CORS setup.
```

This means I can swap Postgres for any other database by only touching Infrastructure — Application and Domain don't change.

**File:** `MiniWMS.sln` → project references

---

**Q: Why no repository layer?**

A: I chose Pattern D — inject `MiniWmsDbContext` directly into services. EF Core's `DbSet<T>` already acts as a repository and `DbContext` already acts as a unit of work. Adding a repository abstraction would be a leaky abstraction (you'd have to expose `IQueryable<T>` to get the same flexibility) and adds a maintenance surface with no benefit given this stack. If we ever needed to swap ORMs, that's an Infrastructure concern, and the service interface boundary in Application already isolates the Api layer from that change.

**File:** `MiniWMS.Infrastructure/Services/InventoryOperationsService.cs:11-13`

---

**Q: Why FK-only entities — no navigation properties?**

A: Two reasons. First: `System.Text.Json` will serialize navigation properties, and if you have circular references (Item → InventoryBalance → Item) you get a runtime `JsonException`. EF Core lazy-loading can also create N+1 query problems silently. Second: explicit FKs make the data model easier to reason about — you always know exactly what's being loaded. The trade-off is more explicit joins, which is fine at this scale.

**File:** `MiniWMS.Domain/Entities/InventoryBalance.cs:1-12`

---

## Database + EF Core

**Q: Why `UseSnakeCaseNamingConvention()`?**

A: Supabase's Realtime service (for live frontend updates) subscribes to WAL (Write-Ahead Log) events. The WAL uses the actual Postgres column names. If EF Core maps `QuantityOnHand` to `QuantityOnHand` (PascalCase), the WAL event key is `QuantityOnHand` — but Postgres convention is snake_case, and Supabase Realtime matches on the exact column name. `UseSnakeCaseNamingConvention()` ensures EF writes `quantity_on_hand` in the DB, which matches what Realtime publishes.

**File:** `MiniWMS.Api/Program.cs:33-34`

---

**Q: What's a ConcurrencyToken and why do you use it here?**

A: A ConcurrencyToken is a value EF Core appends to UPDATE statements as a `WHERE` clause predicate. If two requests load the same `InventoryBalance`, both read `ConcurrencyToken = "abc"`. Request A updates it and sets the token to a new Guid. When Request B tries to save, EF generates `UPDATE ... WHERE concurrency_token = 'abc'` — but the row now has a different token, so zero rows are affected, and EF throws `DbUpdateConcurrencyException`. I catch that and return 409.

I chose optimistic locking over `SELECT FOR UPDATE` (pessimistic) because most inventory ops are non-conflicting. Pessimistic locking serializes all ops on the same row, killing throughput in a warehouse scanning 500 items/minute.

**File:** `MiniWMS.Infrastructure/Services/InventoryOperationsService.cs:44,98` (token set before SaveChanges)
`MiniWMS.Infrastructure/Persistence/MiniWmsDbContext.cs` → `OnModelCreating` (token configured)

---

**Q: What's the difference between `DbUpdateConcurrencyException` and `DbUpdateException`?**

A: Two different failure modes, both mapped to 409.

- `DbUpdateConcurrencyException`: EF-level optimistic lock failure. Zero rows were updated because the ConcurrencyToken changed between read and write. Another writer beat you.
- `DbUpdateException`: DB-level constraint violation. The INSERT or UPDATE violated a unique index or NOT NULL constraint. In this codebase, this happens when two concurrent requests both pass the OperationId existence check (race condition) and both try to INSERT an `InventoryMovement` with the same `OperationId` — the unique index on `operation_id` fires and the second one gets `DbUpdateException`.

**File:** `MiniWMS.Infrastructure/Services/InventoryOperationsService.cs:67-77`

---

## Inventory Operations

**Q: Explain your idempotency pattern.**

A: Every mutating inventory operation takes an `OperationId` (client-generated UUID). The service does an `AnyAsync` pre-check BEFORE any mutation:

```csharp
if (await _db.InventoryMovements.AnyAsync(m => m.OperationId == req.OperationId))
    return new OperationResult(false, 409, ApiErrors.Conflict("ALREADY_PROCESSED", ...));
```

This is the same pattern as AWS SQS deduplication IDs and Stripe idempotency keys. Warehouse scanners operate on unreliable RF networks — a scan event can fire twice. Without idempotency, you get double inventory movements and corrupted balances.

The unique index on `operation_id` is a last-resort safety net for the race condition where two requests both pass the pre-check simultaneously. That second failure path is caught via `DbUpdateException`.

**File:** `MiniWMS.Infrastructure/Services/InventoryOperationsService.cs:17-20`
`MiniWMS.Infrastructure/Persistence/MiniWmsDbContext.cs` → `HasIndex(m => m.OperationId).IsUnique()`

---

**Q: Walk me through a `MoveAsync` call.**

A:
1. OperationId pre-check (return 409 if already processed)
2. `BeginTransactionAsync()` — explicit transaction wraps both balance updates
3. Load source balance; return 409 if null or insufficient QOH
4. Decrement source `QuantityOnHand`, set new `ConcurrencyToken`
5. Upsert destination balance (INSERT if new location, UPDATE if exists), increment QOH
6. Add `InventoryMovement` record (audit trail)
7. `SaveChangesAsync()` + `CommitAsync()`
8. Catch `DbUpdateConcurrencyException` → 409, catch `DbUpdateException` (unique violation) → 409

The explicit transaction ensures source and destination update atomically. If either SaveChanges fails, both roll back.

**File:** `MiniWMS.Infrastructure/Services/InventoryOperationsService.cs:80-154`

---

**Q: Why is `QuantityReserved` always 0?**

A: By design for this scope. Reservation/allocation logic (wave picking, hard allocation) would require a separate reservation service that decrements `QuantityReserved` when an order is allocated and restores it on cancellation. That's a Phase 6+ feature. `QuantityReserved` is in the schema as an extension point — the column exists, the constraint is enforced (can't go negative), but no code writes to it yet. I'd call this out proactively in any real production review.

**File:** `MiniWMS.Domain/Entities/InventoryBalance.cs:8`

---

## Picking Workflow

**Q: How does `GeneratePickTicketAsync` select locations?**

A: For each order line, it finds the inventory balance with the most stock (`OrderByDescending(b => b.QuantityOnHand)`) that (a) has enough to cover the ordered quantity and (b) is at a pickable location (joined against `Locations.Where(l => l.IsPickable)`). If no location has enough stock, the pick ticket line is created with status `Skipped` instead of `Pending`. This is a "best effort" allocation — the ticket is still created so the picker can handle exceptions manually.

**File:** `MiniWMS.Infrastructure/Services/PickingService.cs:83-101`

---

**Q: What prevents a scan pick from decrementing the wrong location?**

A: `ScanPickAsync` validates three things before touching any balance:
1. `line.ItemId != req.ItemId` → 409 WRONG_ITEM
2. `line.LocationId != req.LocationId` → 409 WRONG_LOCATION
3. `balance.QuantityOnHand < req.QuantityPicked` → 409 INSUFFICIENT_INVENTORY

Only after all three pass does it decrement the balance and create the `InventoryMovement`. The pick ticket line ID itself is the anchor — you can only scan what the system assigned you.

**File:** `MiniWMS.Infrastructure/Services/PickingService.cs:132-159`

---

## API Design

**Q: Why 422 instead of 400 for validation errors?**

A: 400 Bad Request is semantically "I couldn't parse your request." 422 Unprocessable Entity means "I parsed it, I understand it, but the content is invalid." Model validation failures (missing required fields, wrong types) are the latter — the JSON was valid, but the values violate the schema. It's a more precise signal to API clients about what kind of fix is needed.

**File:** `MiniWMS.Api/Program.cs:11-24` (`InvalidModelStateResponseFactory`)

---

**Q: What's your error response shape and why is it consistent?**

A: All errors return `{ error: string, code: string, details: string[] }`. `error` is human-readable, `code` is machine-readable (for client-side switch statements), `details` is an array for validation failures listing each field violation. Consistency is enforced by routing all error construction through `ApiErrors.cs` — no controller can construct a different shape ad hoc.

**File:** `MiniWMS.Application/ApiErrors.cs`

---

## Testing

**Q: Why integration tests instead of unit tests?**

A: Unit tests of services that talk to a database require mocking `DbContext`, which is notoriously unreliable — LINQ behavior in mocks diverges from EF Core's actual query translation, and you lose confidence that your queries actually work. I use `WebApplicationFactory<Program>` with an InMemory database — the full DI graph is wired, real service implementations run, and the HTTP stack is exercised. The test I'm most proud of (`MoveAsync_CommitsPersistToDb`) re-reads balances using a completely fresh `DbContext` scope to prove the transaction actually committed, not just that in-memory state looked correct.

**File:** `MiniWMS.Tests/Infrastructure/TestWebAppFactory.cs`
`MiniWMS.Tests/InventoryOperationsTests.cs`

---

**Q: What does `AppStartsClean_NoDiErrors` actually test?**

A: It boots the full `WebApplicationFactory<Program>` and accesses `.Server`. ASP.NET Core validates the entire DI registration graph at startup — any missing registration throws `InvalidOperationException` before the first request is handled. This test catches the `practice/beta` class of bug: you add a constructor dependency, implement the class, but forget to register it in Program.cs. Build succeeds; this test fails immediately.

**File:** `MiniWMS.Tests/InventoryOperationsTests.cs:15-21`

---

## Event Sourcing Readiness

**Q: How close is this to event sourcing?**

A: One abstraction away. `InventoryBalance` is a projection of `InventoryMovement` events — if you replayed all movements in order (Receive +50, Move -20, Adjust +5...), you'd reconstruct the current balance. The data model already enforces this: every balance mutation creates a corresponding `InventoryMovement` record with `OperationId`, type, quantity, and from/to locations. To go full event sourcing, you'd derive balance from a replay query instead of storing it directly. This is a natural extension for audit compliance (regulators often require a full audit trail) or replay-based debugging.

**File:** `MiniWMS.Domain/Entities/InventoryMovement.cs`, `MiniWMS.Domain/Entities/MovementType.cs`
