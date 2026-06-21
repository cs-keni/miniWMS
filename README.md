# MiniWMS

A mini Warehouse Management System backend built in C#/.NET 8. Covers the full WMS loop: receive inventory → move stock → create orders → generate pick tickets → scan-confirm picks.

Built as interview prep and ePortfolio piece demonstrating clean architecture, EF Core patterns, idempotency, optimistic concurrency, and integration testing in a real-world domain.

---

## Stack

- **Runtime:** .NET 8 / ASP.NET Core Web API
- **ORM:** EF Core 8 + Npgsql (Supabase Postgres)
- **Auth:** Supabase JWT (Bearer token)
- **Docs:** Swagger / Swashbuckle
- **Tests:** xUnit + `WebApplicationFactory` (InMemory DB)

---

## Architecture

```
MiniWMS.sln
├── MiniWMS.Api             Controllers, Program.cs, DI wiring, Swagger, JWT/CORS
├── MiniWMS.Application     Service interfaces, DTOs, ApiErrors (no EF, no HTTP)
├── MiniWMS.Domain          Entities, enums (pure C# — zero dependencies)
├── MiniWMS.Infrastructure  DbContext, EF migrations, service implementations, seed data
└── MiniWMS.Tests           Integration tests (WebApplicationFactory + InMemory DB)
```

**Dependency rule:** Domain ← Application ← Infrastructure → Api. Application never references Infrastructure. This means swapping the database touches only Infrastructure.

**Key patterns:**
- **Pattern D** — `MiniWmsDbContext` injected directly into services (no repository layer)
- **FK-only entities** — no navigation properties; eliminates circular serialization risk
- **OperationId idempotency** — all mutating ops accept a client UUID; duplicate calls return 409
- **Optimistic concurrency** — `ConcurrencyToken` (Guid) on `InventoryBalance`; catch `DbUpdateConcurrencyException` → 409
- **Explicit transactions** — `BeginTransactionAsync` / `CommitAsync` in every multi-step service method

---

## Domain Model

```
Item
  └── InventoryBalance (ItemId, LocationId, QuantityOnHand)
        └── InventoryMovement (OperationId, MovementType, Quantity, From/To)

Warehouse
  └── Location (IsPickable)

Order
  └── OrderLine (ItemId, QuantityOrdered, QuantityPicked)
        └── PickTicket (1:1 with Order)
              └── PickTicketLine (ItemId, LocationId, QuantityToPick)
```

---

## Endpoints

| Method | Path | Description |
|--------|------|-------------|
| GET | `/health` | Health check |
| POST | `/api/items` | Create item |
| GET | `/api/items` | List all items |
| GET | `/api/items/{id}` | Get item by ID |
| GET | `/api/items/by-sku/{sku}` | Get item by SKU |
| GET | `/api/items/by-barcode/{barcode}` | Get item by barcode |
| POST | `/api/warehouses` | Create warehouse |
| GET | `/api/warehouses` | List warehouses |
| POST | `/api/locations` | Create location |
| GET | `/api/locations` | List locations |
| GET | `/api/warehouses/{id}/locations` | Locations in warehouse |
| GET | `/api/inventory/items/{id}/balances` | Balances for item |
| GET | `/api/inventory/locations/{id}/balances` | Balances at location |
| POST | `/api/inventory/receive` | Receive inventory |
| POST | `/api/inventory/move` | Move between locations |
| POST | `/api/inventory/adjust` | Adjust quantity |
| POST | `/api/orders` | Create order |
| GET | `/api/orders` | List orders |
| GET | `/api/orders/{id}` | Get order |
| GET | `/api/orders/{id}/lines` | Get order lines |
| POST | `/api/orders/{id}/pick-ticket` | Generate pick ticket |
| GET | `/api/pick-tickets/{id}` | Get pick ticket |
| GET | `/api/pick-tickets/{id}/lines` | Get pick ticket lines |
| POST | `/api/pick-tickets/scan` | Scan-confirm a pick |
| POST | `/api/pick-tickets/{id}/complete` | Complete pick ticket |

---

## Running Locally

**Prerequisites:** .NET 8 SDK, a Supabase project (or any Postgres instance).

```bash
# 1. Clone
git clone https://github.com/cs-keni/miniWMS.git
cd miniWMS

# 2. Set connection string
# Edit MiniWMS.Api/appsettings.json — fill in your Supabase host, password, and project URL
# Or create MiniWMS.Api/appsettings.Development.json (git-ignored) with the real values

# 3. Apply database schema (first time only)
# Run the SQL from MiniWMS.Infrastructure/Migrations/ in your Supabase SQL Editor
# Or use: dotnet ef database update --project MiniWMS.Infrastructure --startup-project MiniWMS.Api

# 4. Run
dotnet run --project MiniWMS.Api
# Seed data is applied automatically on first run (dev environment, empty DB)
# Swagger UI: http://localhost:5000/swagger

# 5. Test
dotnet test
```

**Seed data (auto-applied in dev):**
- 2 warehouses: WH-EAST, WH-WEST
- 3 locations: A-01-01, A-01-02, B-02-01 (all pickable)
- 3 items: SKU-WIDGET-A, SKU-WIDGET-B, SKU-GADGET-X
- 6 inventory balances (total ~290 units across all items/locations)

All seed IDs are deterministic — see `docs/demo.http` for hardcoded values.

---

## Tests

```bash
dotnet test
```

Integration tests use `WebApplicationFactory<Program>` with an InMemory database. Each test class gets an isolated database (unique name per factory instance).

**Test coverage:**
- `AppStartsClean_NoDiErrors` — full DI graph validation on startup
- `Move_UpdatesBothBalancesAtomically` — source decremented, dest incremented, 1 movement row
- `MoveAsync_CommitsPersistToDb` — re-reads via fresh DbContext scope to prove transaction committed
- `ReceiveAsync_DuplicateOperationId_CreatesExactlyOneMovement` — idempotency: second call → 409, exactly 1 row
- `GetByItem_ReturnsBalancesForCorrectDimension` — item-scoped query returns only correct item's balances

---

## Configuration

`appsettings.json` ships with placeholder values. Override locally:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=db.xxx.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=YOUR_PASSWORD;SSL Mode=Require;Trust Server Certificate=true"
  },
  "Supabase": {
    "Url": "https://xxx.supabase.co"
  },
  "AllowedOrigin": "https://your-frontend.vercel.app"
}
```

---

## Project Context

Built in 4 days as interview preparation for a Warehouse Management System role. Phase 4 includes 6 bug-practice branches (`practice/alpha` through `practice/eta`) with deliberately planted bugs for cold-read debugging drills.
