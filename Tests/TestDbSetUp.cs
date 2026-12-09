using DataLayer.DataClasses;
using DataLayer.Startup;
using NUnit.Framework;
using Tests.Helpers;

namespace Tests
{
    [SetUpFixture]
    public class TestDbSetUp
    {
        [OneTimeSetUp]
        public void MigrateTestDatabase()
        {
            using var db = new SampleWebAppDb(TestDb.Options);
            DataLayerInitialise.InitialiseThis(db, true);
        }
    }
}
