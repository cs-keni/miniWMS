using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using MiniWMS.Infrastructure.Persistence;

namespace MiniWMS.Tests.Infrastructure;

public class TestWebAppFactory : WebApplicationFactory<Program>
{
    // Unique DB name per factory instance — shared across all scopes within the same factory
    private readonly string _dbName = $"MiniWmsTestDb_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Remove Npgsql-backed DbContextOptions<MiniWmsDbContext>
            var toRemove = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<MiniWmsDbContext>))
                .ToList();
            foreach (var d in toRemove) services.Remove(d);

            // All scopes in this factory share the same in-memory database via identical name
            services.AddDbContext<MiniWmsDbContext>(options =>
                options.UseInMemoryDatabase(_dbName)
                       .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        });
    }

    /// <summary>
    /// Creates a properly scoped DbContext. Dispose the returned scope when done.
    /// </summary>
    public DbScope CreateDbScope()
    {
        var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MiniWmsDbContext>();
        return new DbScope(scope, db);
    }

    public sealed class DbScope : IDisposable
    {
        private readonly IServiceScope _scope;
        public MiniWmsDbContext Db { get; }

        public DbScope(IServiceScope scope, MiniWmsDbContext db)
        {
            _scope = scope;
            Db = db;
        }

        public void Dispose() => _scope.Dispose();
    }
}
