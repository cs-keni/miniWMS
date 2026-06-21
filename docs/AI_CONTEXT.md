# AI Context

Context for AI agents picking up this project cold.

## Project purpose

MiniWMS is a mini Warehouse Management System built as interview prep AND ePortfolio piece. The interview at HOJ Innovations/WarehouseOS is June 24, 2026. Round 2 is a live debugging session (remote into interviewer's machine, 3 planted bugs, ~4 min each).

## Stack

- **Runtime**: .NET 8 / C# / ASP.NET Core Web API
- **ORM**: EF Core 8 + Npgsql 8.0.11
- **Database**: Supabase Postgres (production); InMemory for tests
- **Auth**: Supabase JWT (AddJwtBearer, Authority = Supabase URL + "/auth/v1", Audience = "authenticated")
- **Tests**: xUnit + WebApplicationFactory (Microsoft.AspNetCore.Mvc.Testing 8.0.16)
- **Swagger**: Swashbuckle 6.9.0

## Critical configuration

- `UseSnakeCaseNamingConvention()` on DbContext — required for Supabase Realtime WAL column matching
- `DOTNET_SYSTEM_NET_DISABLEIPV6=1` breaks Npgsql (DivideByZeroException) — do NOT set
- WSL2 has no IPv6 routing to Supabase direct connection → always deliver migrations as SQL to run in Supabase SQL Editor
- `appsettings.json` has placeholder credentials — never commit real credentials

## Domain model (Phase 3 complete)

```
Item → Warehouse → Location → InventoryBalance (ItemId+LocationId unique)
                                     ↓
                              InventoryMovement (OperationId unique)

Order → OrderLine (ItemId)
  ↓
PickTicket (OrderId unique, 1:1) → PickTicketLine (ItemId, LocationId)
```

## All enums use integer storage

`OrderStatus`, `PickTicketStatus`, `PickLineStatus`, `MovementType` — all stored as int in DB.

## Migrations applied to Supabase

1. `20260621052707_InitialCreate` — items, warehouses, locations, inventory_balances, inventory_movements
2. `20260621054700_Phase3OrdersAndPicking` — orders, order_lines, pick_tickets, pick_ticket_lines

## Test setup quirks

- InMemory provider ignores transactions → must ConfigureWarnings to suppress TransactionIgnoredWarning
- DbScope wrapper (in TestWebAppFactory) holds both IServiceScope and MiniWmsDbContext to prevent scope GC
- Unique DB name per factory instance prevents cross-test contamination
