using DataLayer.DataClasses;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServiceLayer.Startup;

namespace Tests.Helpers
{
    /// <summary>
    /// The test database connection string comes from the Tests' appsettings.json (LocalDB by default),
    /// which can be overridden with the environment variable ConnectionStrings__SampleWebAppDbTest, e.g. on Linux.
    /// It has its own name so the web app's database, which the tests would delete, is never used by mistake.
    /// </summary>
    static class TestDb
    {
        public const string NameOfConnectionString = "SampleWebAppDbTest";

        public static readonly string ConnectionString = new ConfigurationBuilder()
            .SetBasePath(System.AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .AddEnvironmentVariables()
            .Build()
            .GetConnectionString(NameOfConnectionString);

        public static SampleWebAppDb Create()
        {
            var options = new DbContextOptionsBuilder<SampleWebAppDb>()
                .UseSqlServer(ConnectionString)
                .Options;
            return new SampleWebAppDb(options);
        }

        /// <summary>
        /// This returns the services registered the same way as the web app does, i.e. via AddServiceLayer
        /// </summary>
        public static IServiceCollection ServiceLayerServices()
        {
            return new ServiceCollection().AddLogging().AddServiceLayer(ConnectionString, false);
        }
    }
}
