#region licence
// The MIT License (MIT)
// 
// Filename: Test01WebAppSmoke.cs
// Date Created: 2026/12/09
// 
// Copyright (c) 2014 Jon Smith (www.selectiveanalytics.com & www.thereformedprogrammer.net)
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.
#endregion
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using DataLayer.DataClasses;
using DataLayer.Startup;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Tests.Helpers;

namespace Tests.UnitTests.Group07Web
{
    class Test01WebAppSmoke
    {
        private WebApplicationFactory<Program> _factory;
        private HttpClient _client;

        [OneTimeSetUp]
        public void FixtureSetUp()
        {
            using (var db = new SampleWebAppDb(TestDb.Options))
            {
                DataLayerInitialise.InitialiseThis(db, true);
                DataLayerInitialise.ResetBlogs(db, TestDataSelection.Small);
            }
            _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("ConnectionStrings:" + SampleWebAppDb.ConnectionStringName, TestDb.ConnectionString);
            });
            _client = _factory.CreateClient();
        }

        [OneTimeTearDown]
        public void FixtureTearDown()
        {
            _client.Dispose();
            _factory.Dispose();
        }

        [Test]
        public void Check00AppUsesTestDatabase()
        {
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SampleWebAppDb>();
                new SqlConnectionStringBuilder(db.Database.GetConnectionString()).InitialCatalog
                    .ShouldEqual(new SqlConnectionStringBuilder(TestDb.ConnectionString).InitialCatalog);
            }
        }

        [TestCase("/", "Index - SampleMvcWebApp")]
        [TestCase("/Blogs", "Blogs")]
        [TestCase("/Posts", "Posts")]
        [TestCase("/Tags", "Tags")]
        public async Task Check01PageReturnsOk(string url, string expectedText)
        {
            //ATTEMPT
            var response = await _client.GetAsync(url);
            var html = await response.Content.ReadAsStringAsync();

            //VERIFY
            response.StatusCode.ShouldEqual(HttpStatusCode.OK, html);
            html.ShouldContain(expectedText);
        }
    }
}
