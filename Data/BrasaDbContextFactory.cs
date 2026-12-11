// File: Data/BrasaDbContextFactory.cs
using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Brasa.Data;

/// <summary>
/// Design-time factory enabling EF Core CLI tooling (migrations and database updates) to instantiate <see cref="BrasaDbContext"/>.
/// </summary>
public class BrasaDbContextFactory : IDesignTimeDbContextFactory<BrasaDbContext>
{
    private const string FallbackConnectionString =
        "Server=(localdb)\\mssqllocaldb;Database=BrasaDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

    /// <summary>
    /// Creates a configured <see cref="BrasaDbContext"/> instance for EF Core design-time commands.
    /// </summary>
    public BrasaDbContext CreateDbContext(string[] args)
    {
        string basePath = Directory.GetCurrentDirectory();

        IConfigurationRoot configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .Build();

        string connectionString = configuration.GetConnectionString("DefaultConnection") ?? FallbackConnectionString;
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = FallbackConnectionString;
        }

        var optionsBuilder = new DbContextOptionsBuilder<BrasaDbContext>();
        BrasaDbContext.ConfigureSqlServer(optionsBuilder, connectionString);

        return new BrasaDbContext(optionsBuilder.Options);
    }
}
