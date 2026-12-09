using System;
using System.IO;
using DataLayer.DataClasses;
using DataLayer.Startup;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServiceLayer.Startup;

namespace Tests.Helpers
{
    internal static class TestDb
    {
        private const string TestDatabaseName = "SampleWebAppDb-Test";

        public static string ConnectionString
        {
            get
            {
                var fromEnv = Environment.GetEnvironmentVariable("ConnectionStrings__SampleWebAppDbTest");
                var connectionString = string.IsNullOrWhiteSpace(fromEnv) ? DevelopmentServerWithTestDatabase() : fromEnv;
                var databaseName = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
                if (!databaseName.Contains("Test", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(
                        $"ConnectionStrings__SampleWebAppDbTest must name a test database (got '{databaseName}'), because the tests reset its data.");
                return connectionString;
            }
        }

        private static string DevelopmentServerWithTestDatabase()
        {
            var webAppDevSettings = new ConfigurationBuilder()
                .SetBasePath(Path.Combine(TestFileHelpers.GetSolutionDirectory(), "SampleWebApp"))
                .AddJsonFile("appsettings.Development.json", optional: false)
                .Build();
            var builder = new SqlConnectionStringBuilder(webAppDevSettings.GetConnectionString("SampleWebAppDb"))
            {
                InitialCatalog = TestDatabaseName
            };
            return builder.ConnectionString;
        }

        public static ServiceProvider BuildServiceProvider()
        {
            return new ServiceCollection().AddServiceLayer(ConnectionString, false).BuildServiceProvider();
        }

        public static SampleWebAppDb CreateDb()
        {
            return new SampleWebAppDb(new DbContextOptionsBuilder<SampleWebAppDb>().UseSqlServer(ConnectionString).Options);
        }

        public static void InitialiseThis(bool canCreateDatabase)
        {
            using (var services = BuildServiceProvider())
                DataLayerInitialise.InitialiseThis(services, canCreateDatabase);
        }

        public static void InitialiseAndReset(TestDataSelection selection)
        {
            InitialiseThis(true);
            using (var db = CreateDb())
                DataLayerInitialise.ResetBlogs(db, selection);
        }
    }
}
