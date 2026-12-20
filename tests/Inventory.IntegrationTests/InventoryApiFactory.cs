using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Inventory.IntegrationTests;

/// <summary>
/// Starts a real SQL Server in Docker (Testcontainers) and runs the API against it,
/// so these tests exercise the same database engine used in production.
/// </summary>
public class InventoryApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder().Build();

    public async Task InitializeAsync()
    {
        await _sqlServer.StartAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _sqlServer.DisposeAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connection = new SqlConnectionStringBuilder(_sqlServer.GetConnectionString())
        {
            InitialCatalog = "InventoryTests"
        };

        builder.UseSetting("ConnectionStrings:Inventory", connection.ConnectionString);
    }
}
