using DataLayer.Startup;
using NUnit.Framework;
using Tests.Helpers;

namespace Tests
{
    /// <summary>
    /// This runs once before all the tests and (re)creates the test database so that it matches the current EF Core model
    /// </summary>
    [SetUpFixture]
    public class TestDatabaseSetup
    {
        [OneTimeSetUp]
        public void CreateTestDatabase()
        {
            using (var db = TestDb.Create())
            {
                DataLayerInitialise.InitialiseThis(db, canCreateDatabase: true, recreateDatabase: true);
            }
        }
    }
}
