using System;
using System.IO;
using DataLayer.DataClasses;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Tests.Helpers
{
    internal static class TestDb
    {
        public const string ConnectionStringEnvironmentVariable = "ConnectionStrings__SampleWebAppDbTest";
        public const string DefaultDatabaseName = "SampleWebAppDb-Test";

        public static readonly string ConnectionString = FormTestConnectionString();

        public static readonly DbContextOptions<SampleWebAppDb> Options =
            new DbContextOptionsBuilder<SampleWebAppDb>().UseSqlServer(ConnectionString).Options;

        private static string FormTestConnectionString()
        {
            var connectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                var devAppConnection = new ConfigurationBuilder()
                    .AddJsonFile(FindDevelopmentAppSettings())
                    .Build()
                    .GetConnectionString(SampleWebAppDb.ConnectionStringName);
                connectionString = new SqlConnectionStringBuilder(devAppConnection) { InitialCatalog = DefaultDatabaseName }.ConnectionString;
            }

            var databaseName = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
            if (databaseName.IndexOf("test", StringComparison.OrdinalIgnoreCase) < 0)
                throw new InvalidOperationException(
                    $"The tests reset the database, so {ConnectionStringEnvironmentVariable} must name a test database (its name must contain 'Test'), not '{databaseName}'.");
            return connectionString;
        }

        private static string FindDevelopmentAppSettings()
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, "SampleWebApp", "appsettings.Development.json");
                if (File.Exists(candidate))
                    return candidate;
            }
            throw new FileNotFoundException(
                $"Set {ConnectionStringEnvironmentVariable} or provide SampleWebApp/appsettings.Development.json to locate the test SQL Server.");
        }
    }
}
