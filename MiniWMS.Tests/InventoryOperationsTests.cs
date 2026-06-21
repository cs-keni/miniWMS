using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Domain.Entities;
using MiniWMS.Tests.Infrastructure;

namespace MiniWMS.Tests;

public class InventoryOperationsTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    private readonly HttpClient _client;

    public InventoryOperationsTests(TestWebAppFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<(Guid itemId, Guid loc1Id, Guid loc2Id)> SeedBasicDataAsync()
    {
        var itemId = Guid.NewGuid();
        var loc1Id = Guid.NewGuid();
        var loc2Id = Guid.NewGuid();
        var whId = Guid.NewGuid();

        using var scope = _factory.CreateDbScope();
        var db = scope.Db;

        db.Warehouses.Add(new Warehouse { Id = whId, Code = $"WH-{whId:N}", Name = "Test WH", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
        db.Items.Add(new Item { Id = itemId, Sku = $"SKU-{itemId:N}", Name = "Test Item", Barcode = $"BAR-{itemId:N}", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
        db.Locations.AddRange(
            new Location { Id = loc1Id, WarehouseId = whId, Code = $"L1-{loc1Id:N}", Zone = "A", Aisle = "01", Shelf = "01", Bin = "01", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Location { Id = loc2Id, WarehouseId = whId, Code = $"L2-{loc2Id:N}", Zone = "A", Aisle = "01", Shelf = "01", Bin = "02", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        );
        db.InventoryBalances.Add(new InventoryBalance
        {
            Id = Guid.NewGuid(),
            ItemId = itemId,
            LocationId = loc1Id,
            QuantityOnHand = 100,
            QuantityReserved = 0,
            ConcurrencyToken = Guid.NewGuid()
        });

        await db.SaveChangesAsync();
        return (itemId, loc1Id, loc2Id);
    }

    [Fact]
    public void AppStartsClean_NoDiErrors()
    {
        // Accessing .Server forces full DI container build — surfaces missing DI registrations
        Assert.NotNull(_factory.Server);
    }

    [Fact]
    public async Task Move_UpdatesBothBalancesAtomically()
    {
        var (itemId, loc1Id, loc2Id) = await SeedBasicDataAsync();
        var operationId = Guid.NewGuid();

        var response = await _client.PostAsJsonAsync("/api/inventory/move", new
        {
            operationId,
            itemId,
            fromLocationId = loc1Id,
            toLocationId = loc2Id,
            quantity = 40,
            reason = "Test move",
            createdBy = "test"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = _factory.CreateDbScope();
        var db = scope.Db;

        var source = await db.InventoryBalances
            .FirstOrDefaultAsync(b => b.ItemId == itemId && b.LocationId == loc1Id);
        var dest = await db.InventoryBalances
            .FirstOrDefaultAsync(b => b.ItemId == itemId && b.LocationId == loc2Id);

        Assert.NotNull(source);
        Assert.NotNull(dest);
        Assert.Equal(60, source.QuantityOnHand);
        Assert.Equal(40, dest.QuantityOnHand);

        var movCount = await db.InventoryMovements.CountAsync(m => m.OperationId == operationId);
        Assert.Equal(1, movCount);
    }

    [Fact]
    public async Task MoveAsync_CommitsPersistToDb()
    {
        var (itemId, loc1Id, loc2Id) = await SeedBasicDataAsync();

        var response = await _client.PostAsJsonAsync("/api/inventory/move", new
        {
            operationId = Guid.NewGuid(),
            itemId,
            fromLocationId = loc1Id,
            toLocationId = loc2Id,
            quantity = 10,
            reason = "Persist test",
            createdBy = "test"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Fresh scope proves data actually persisted (not just in-memory change tracker)
        using var freshScope = _factory.CreateDbScope();
        var dest = await freshScope.Db.InventoryBalances
            .FirstOrDefaultAsync(b => b.ItemId == itemId && b.LocationId == loc2Id);

        Assert.NotNull(dest);
        Assert.Equal(10, dest.QuantityOnHand);
    }

    [Fact]
    public async Task ReceiveAsync_DuplicateOperationId_CreatesExactlyOneMovement()
    {
        var (itemId, loc1Id, _) = await SeedBasicDataAsync();
        var operationId = Guid.NewGuid();
        var payload = new
        {
            operationId,
            itemId,
            toLocationId = loc1Id,
            quantity = 5,
            reason = "Idempotency test",
            createdBy = "test"
        };

        var first = await _client.PostAsJsonAsync("/api/inventory/receive", payload);
        var second = await _client.PostAsJsonAsync("/api/inventory/receive", payload);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

        using var scope = _factory.CreateDbScope();
        var count = await scope.Db.InventoryMovements.CountAsync(m => m.OperationId == operationId);
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task GetByItem_ReturnsBalancesForCorrectDimension()
    {
        Guid item1Id, item2Id;

        using (var scope = _factory.CreateDbScope())
        {
            var db = scope.Db;
            var whId = Guid.NewGuid();
            item1Id = Guid.NewGuid();
            item2Id = Guid.NewGuid();
            var locId = Guid.NewGuid();

            db.Warehouses.Add(new Warehouse { Id = whId, Code = $"WH3-{whId:N}", Name = "WH3", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            db.Items.AddRange(
                new Item { Id = item1Id, Sku = $"I1-{item1Id:N}", Name = "Item 1", Barcode = $"B1-{item1Id:N}", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
                new Item { Id = item2Id, Sku = $"I2-{item2Id:N}", Name = "Item 2", Barcode = $"B2-{item2Id:N}", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
            );
            db.Locations.Add(new Location { Id = locId, WarehouseId = whId, Code = $"L-{locId:N}", Zone = "A", Aisle = "01", Shelf = "01", Bin = "01", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            db.InventoryBalances.AddRange(
                new InventoryBalance { Id = Guid.NewGuid(), ItemId = item1Id, LocationId = locId, QuantityOnHand = 20, QuantityReserved = 0, ConcurrencyToken = Guid.NewGuid() },
                new InventoryBalance { Id = Guid.NewGuid(), ItemId = item2Id, LocationId = locId, QuantityOnHand = 30, QuantityReserved = 0, ConcurrencyToken = Guid.NewGuid() }
            );
            await db.SaveChangesAsync();
        }

        var response = await _client.GetAsync($"/api/inventory/items/{item1Id}/balances");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var balances = await response.Content.ReadFromJsonAsync<List<InventoryBalance>>();
        Assert.NotNull(balances);
        Assert.All(balances, b => Assert.Equal(item1Id, b.ItemId));
        Assert.DoesNotContain(balances, b => b.ItemId == item2Id);
    }
}
