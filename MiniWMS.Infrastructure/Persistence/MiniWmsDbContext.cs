using Microsoft.EntityFrameworkCore;
using MiniWMS.Domain.Entities;

namespace MiniWMS.Infrastructure.Persistence;

public class MiniWmsDbContext : DbContext
{
    public MiniWmsDbContext(DbContextOptions<MiniWmsDbContext> options) : base(options) { }

    public DbSet<Item> Items => Set<Item>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<InventoryBalance> InventoryBalances => Set<InventoryBalance>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<PickTicket> PickTickets => Set<PickTicket>();
    public DbSet<PickTicketLine> PickTicketLines => Set<PickTicketLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Item: unique SKU and Barcode
        modelBuilder.Entity<Item>()
            .HasIndex(i => i.Sku).IsUnique();
        modelBuilder.Entity<Item>()
            .HasIndex(i => i.Barcode).IsUnique();

        // Warehouse: unique Code
        modelBuilder.Entity<Warehouse>()
            .HasIndex(w => w.Code).IsUnique();

        // InventoryBalance: one balance record per item+location pair
        modelBuilder.Entity<InventoryBalance>()
            .HasIndex(b => new { b.ItemId, b.LocationId }).IsUnique();
        modelBuilder.Entity<InventoryBalance>()
            .Property(b => b.ConcurrencyToken).IsConcurrencyToken();

        // InventoryMovement: idempotency key must be unique
        modelBuilder.Entity<InventoryMovement>()
            .HasIndex(m => m.OperationId).IsUnique();

        // Order: unique order number
        modelBuilder.Entity<Order>()
            .HasIndex(o => o.OrderNumber).IsUnique();

        // PickTicket: one pick ticket per order (1:1 in this model)
        modelBuilder.Entity<PickTicket>()
            .HasIndex(pt => pt.OrderId).IsUnique();
    }
}
