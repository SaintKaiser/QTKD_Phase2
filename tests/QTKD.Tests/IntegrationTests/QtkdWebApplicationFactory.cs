using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using QTKD.Api.Infrastructure.Data;

namespace QTKD.Tests.IntegrationTests;

public class QtkdWebApplicationFactory : WebApplicationFactory<Program>
{
    public string TestConnectionString { get; }

    public QtkdWebApplicationFactory()
    {
        var config = new ConfigurationBuilder()
            .AddUserSecrets<QtkdWebApplicationFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var baseConnection = Environment.GetEnvironmentVariable("QTKD_TEST_CONNECTION_STRING")
            ?? config.GetConnectionString("DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=qtkd_test_db;Username=postgres;Password=postgres";

        var builder = new NpgsqlConnectionStringBuilder(baseConnection)
        {
            Database = "qtkd_test_db"
        };
        TestConnectionString = builder.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", TestConnectionString);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<QtkdDbContext>>();
            services.AddDbContext<QtkdDbContext>(options =>
                options.UseNpgsql(TestConnectionString));
        });
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
        await DbInitializer.SeedAsync(db);
    }
}
