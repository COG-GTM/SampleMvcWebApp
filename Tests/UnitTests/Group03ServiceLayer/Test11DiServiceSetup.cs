#region licence
// The MIT License (MIT)
// 
// Filename: Test11DiServiceSetup.cs
// Date Created: 2014/05/22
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
using System;
using System.Collections.Generic;
using System.Linq;
using DataLayer.DataClasses;
using DataLayer.DataClasses.Concrete;
using DataLayer.Startup;
using GenericServices;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ServiceLayer.PostServices;
using ServiceLayer.Startup;
using Tests.Helpers;

namespace Tests.UnitTests.Group03ServiceLayer
{
    [TestFixture]
    public class Test11DiServiceSetup
    {

        [OneTimeSetUp]
        public void FixtureSetUp()
        {
            using (var db = new SampleWebAppDb(TestDbHelper.Options))
            {
                DataLayerInitialise.ResetBlogs(db, TestDataSelection.Small);
            }
        }


        //-------------------------------------
        //DataLayer

        [Test]
        public void CheckSetupDbContextScopedItems()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddDataLayer(TestDbHelper.ConnectionString, false);
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            SampleWebAppDb scope1Instance;
            using (var scope = provider.CreateScope())
            {
                scope1Instance = scope.ServiceProvider.GetRequiredService<SampleWebAppDb>();
                var instance2 = scope.ServiceProvider.GetRequiredService<SampleWebAppDb>();
                Assert.That(scope1Instance, Is.Not.Null);
                Assert.That(scope1Instance, Is.SameAs(instance2));
            }
            using (var scope = provider.CreateScope())
            {
                Assert.That(scope.ServiceProvider.GetRequiredService<SampleWebAppDb>(), Is.Not.SameAs(scope1Instance));
            }
        }


        //---------------------------------------------
        //ServiceLayer, which also resolves DataLayer

        [Test]
        public void Test10ServiceSetupServiceLayer()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddServiceLayer(TestDbHelper.ConnectionString, false);
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            CheckExampleServicesResolve(provider);
        }


        [Test]
        public void Test15SetupServiceLayerCrudServices()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddServiceLayer(TestDbHelper.ConnectionString, false);
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var instance = scope.ServiceProvider.GetRequiredService<ICrudServices>();
                Assert.That(instance, Is.Not.Null);
                Assert.That(instance.Context, Is.SameAs(scope.ServiceProvider.GetRequiredService<SampleWebAppDb>()));
                Assert.That(scope.ServiceProvider.GetRequiredService<ICrudServicesAsync>(), Is.Not.Null);
            }
        }

        [Test]
        public void Test16UseServiceLayerCrudServices()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddServiceLayer(TestDbHelper.ConnectionString, false);
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<ICrudServices>();
                service.ReadManyNoTracked<Post>().ToList().Count.ShouldEqual(3);
                service.ReadManyNoTracked<SimplePostDto>().ToList().Count.ShouldEqual(3);
            }
        }

        //------------------------------------------------------
        //MVC layer

        [Test]
        public void Test20ViaMvcSetup()
        {
            //SETUP
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:" + SampleWebAppDb.ConnectionStringName, TestDbHelper.ConnectionString);
                builder.UseSetting("HostType", "LocalHost");
                builder.ConfigureAppConfiguration((context, config) => config.AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["ConnectionStrings:" + SampleWebAppDb.ConnectionStringName] = TestDbHelper.ConnectionString,
                    ["HostType"] = "LocalHost"
                }));
            });

            //ATTEMPT & VERIFY
            CheckExampleServicesResolve(factory.Services);
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SampleWebAppDb>();
                new SqlConnectionStringBuilder(db.Database.GetConnectionString()).InitialCatalog
                    .ShouldEqual(new SqlConnectionStringBuilder(TestDbHelper.ConnectionString).InitialCatalog);
            }
        }

        //-------------------------------------------------------
        //private helper

        private static void CheckExampleServicesResolve(IServiceProvider provider)
        {
            using (var scope = provider.CreateScope())
            {
                //DataLayer
                var db1 = scope.ServiceProvider.GetRequiredService<SampleWebAppDb>();
                var db2 = scope.ServiceProvider.GetRequiredService<SampleWebAppDb>();
                Assert.That(db1, Is.Not.Null);
                Assert.That(db1, Is.SameAs(db2));

                //ServiceLayer - complex
                var service1 = scope.ServiceProvider.GetRequiredService<IDetailPostService>();
                Assert.That(service1, Is.Not.Null);
                Assert.That(scope.ServiceProvider.GetRequiredService<IDetailPostService>(), Is.SameAs(service1));
                Assert.That(scope.ServiceProvider.GetRequiredService<IDetailPostServiceAsync>(), Is.Not.Null);
                Assert.That(scope.ServiceProvider.GetRequiredService<ICrudServices>(), Is.Not.Null);
            }
        }
    }
}
