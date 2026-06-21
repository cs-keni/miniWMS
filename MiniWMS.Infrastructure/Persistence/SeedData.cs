using Microsoft.EntityFrameworkCore;
using MiniWMS.Domain.Entities;

namespace MiniWMS.Infrastructure.Persistence;

public static class SeedData
{
    public static async Task SeedAsync(MiniWmsDbContext db)
    {
        if (await db.Items.AnyAsync()) return;

        var wh1Id = Guid.Parse("11111111-0000-0000-0000-000000000001");
        var wh2Id = Guid.Parse("11111111-0000-0000-0000-000000000002");

        var loc1Id = Guid.Parse("22222222-0000-0000-0000-000000000001");
        var loc2Id = Guid.Parse("22222222-0000-0000-0000-000000000002");
        var loc3Id = Guid.Parse("22222222-0000-0000-0000-000000000003");

        var item1Id = Guid.Parse("33333333-0000-0000-0000-000000000001");
        var item2Id = Guid.Parse("33333333-0000-0000-0000-000000000002");
        var item3Id = Guid.Parse("33333333-0000-0000-0000-000000000003");

        var now = DateTime.UtcNow;

        db.Warehouses.AddRange(
            new Warehouse { Id = wh1Id, Code = "WH-EAST", Name = "East Distribution Center", CreatedAt = now, UpdatedAt = now },
            new Warehouse { Id = wh2Id, Code = "WH-WEST", Name = "West Distribution Center", CreatedAt = now, UpdatedAt = now }
        );

        db.Locations.AddRange(
            new Location { Id = loc1Id, WarehouseId = wh1Id, Code = "A-01-01", Zone = "A", Aisle = "01", Shelf = "01", Bin = "01", IsPickable = true, CreatedAt = now, UpdatedAt = now },
            new Location { Id = loc2Id, WarehouseId = wh1Id, Code = "A-01-02", Zone = "A", Aisle = "01", Shelf = "01", Bin = "02", IsPickable = true, CreatedAt = now, UpdatedAt = now },
            new Location { Id = loc3Id, WarehouseId = wh2Id, Code = "B-02-01", Zone = "B", Aisle = "02", Shelf = "01", Bin = "01", IsPickable = true, CreatedAt = now, UpdatedAt = now }
        );

        db.Items.AddRange(
            new Item { Id = item1Id, Sku = "SKU-WIDGET-A", Name = "Widget Type A", Barcode = "0001234567890", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Item { Id = item2Id, Sku = "SKU-WIDGET-B", Name = "Widget Type B", Barcode = "0001234567891", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Item { Id = item3Id, Sku = "SKU-GADGET-X", Name = "Gadget Model X", Barcode = "0009876543210", IsActive = true, CreatedAt = now, UpdatedAt = now }
        );

        db.InventoryBalances.AddRange(
            new InventoryBalance { Id = Guid.NewGuid(), ItemId = item1Id, LocationId = loc1Id, QuantityOnHand = 50, QuantityReserved = 0, ConcurrencyToken = Guid.NewGuid() },
            new InventoryBalance { Id = Guid.NewGuid(), ItemId = item1Id, LocationId = loc2Id, QuantityOnHand = 25, QuantityReserved = 0, ConcurrencyToken = Guid.NewGuid() },
            new InventoryBalance { Id = Guid.NewGuid(), ItemId = item2Id, LocationId = loc1Id, QuantityOnHand = 100, QuantityReserved = 0, ConcurrencyToken = Guid.NewGuid() },
            new InventoryBalance { Id = Guid.NewGuid(), ItemId = item2Id, LocationId = loc3Id, QuantityOnHand = 75, QuantityReserved = 0, ConcurrencyToken = Guid.NewGuid() },
            new InventoryBalance { Id = Guid.NewGuid(), ItemId = item3Id, LocationId = loc2Id, QuantityOnHand = 10, QuantityReserved = 0, ConcurrencyToken = Guid.NewGuid() },
            new InventoryBalance { Id = Guid.NewGuid(), ItemId = item3Id, LocationId = loc3Id, QuantityOnHand = 30, QuantityReserved = 0, ConcurrencyToken = Guid.NewGuid() }
        );

        await db.SaveChangesAsync();

        Console.WriteLine("[Seed] Warehouses: WH-EAST={0}, WH-WEST={1}", wh1Id, wh2Id);
        Console.WriteLine("[Seed] Items: Widget-A={0}, Widget-B={1}, Gadget-X={2}", item1Id, item2Id, item3Id);
        Console.WriteLine("[Seed] Locations: A-01-01={0}, A-01-02={1}, B-02-01={2}", loc1Id, loc2Id, loc3Id);
    }
}
