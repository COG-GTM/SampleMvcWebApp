using System;
using DataLayer.DataClasses;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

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
                throw new InvalidOperationException(
                    $"Set {ConnectionStringEnvironmentVariable} to a SQL Server connection string for a test database, e.g. one with Database={DefaultDatabaseName}.");

            var databaseName = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
            if (databaseName.IndexOf("test", StringComparison.OrdinalIgnoreCase) < 0)
                throw new InvalidOperationException(
                    $"The tests reset the database, so {ConnectionStringEnvironmentVariable} must name a test database (its name must contain 'Test'), not '{databaseName}'.");
            return connectionString;
        }

    }
}
