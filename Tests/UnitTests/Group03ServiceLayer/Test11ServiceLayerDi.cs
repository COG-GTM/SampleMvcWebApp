#region licence
// The MIT License (MIT)
// 
// Filename: Test11AutoFacModules.cs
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
using System.Linq;
using DataLayer.DataClasses;
using DataLayer.DataClasses.Concrete;
using DataLayer.Startup;
using GenericServices;
using GenericServices.PublicButHidden;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Tests.Helpers;

namespace Tests.UnitTests.Group03ServiceLayer
{
    [TestFixture]
    public class Test11ServiceLayerDi
    {

        [OneTimeSetUp]
        public void FixtureSetUp()
        {
            TestDb.InitialiseAndReset(TestDataSelection.Small);
        }

        //-------------------------------------
        //DataLayer

        [Test]
        public void CheckSetupDbContextScopedItems()
        {
            //SETUP
            using var provider = TestDb.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var instance1 = scope.ServiceProvider.GetRequiredService<SampleWebAppDb>();
                var instance2 = scope.ServiceProvider.GetRequiredService<SampleWebAppDb>();
                Assert.That(instance1, Is.Not.Null);
                Assert.That(instance2, Is.SameAs(instance1));                       //check that scope is working
            }
        }

        //---------------------------------------------
        //ServiceLayer, which also resolves DataLayer

        [Test]
        public void Test10ServiceSetupServiceLayer()
        {
            //SETUP
            using var provider = TestDb.BuildServiceProvider();

            //ATTEMPT & VERIFY
            CheckExampleServicesResolve(provider);
        }

        [Test]
        public void Test15SetupServiceLayerDirectGenerics()
        {
            //SETUP
            using var provider = TestDb.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var instance = scope.ServiceProvider.GetService<ICrudServices>();
                Assert.That(instance, Is.Not.Null);
                (instance is CrudServices).ShouldEqual(true);
            }
        }

        [Test]
        public void Test16UseServiceLayerDirectGenerics()
        {
            //SETUP
            using var provider = TestDb.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<ICrudServices>();
                var posts = service.ReadManyNoTracked<Post>().ToList();
                posts.Count.ShouldEqual(3);
            }
        }

        //------------------------------------------------------
        //MVC layer

        [Test]
        public void Test20ViaMvcSetup()
        {
            //SETUP
            //Program reads the connection string before Build(), so only an environment variable reaches it in time
            const string appConnectionVar = "ConnectionStrings__SampleWebAppDb";
            var previous = Environment.GetEnvironmentVariable(appConnectionVar);
            Environment.SetEnvironmentVariable(appConnectionVar, TestDb.ConnectionString);
            try
            {
                using var factory = new WebApplicationFactory<Program>();

                //ATTEMPT & VERIFY
                using (var scope = factory.Services.CreateScope())
                    scope.ServiceProvider.GetRequiredService<SampleWebAppDb>().Database.GetDbConnection().Database
                        .ShouldEqual(new SqlConnectionStringBuilder(TestDb.ConnectionString).InitialCatalog);
                CheckExampleServicesResolve(factory.Services);
                using var client = factory.CreateClient();
                var response = client.GetAsync("/Posts").Result;
                ((int)response.StatusCode).ShouldEqual(200);
            }
            finally
            {
                Environment.SetEnvironmentVariable(appConnectionVar, previous);
            }
        }

        //-------------------------------------------------------
        //private helper

        private static void CheckExampleServicesResolve(IServiceProvider provider)
        {
            using (var scope = provider.CreateScope())
            {
                var db1 = scope.ServiceProvider.GetRequiredService<DbContext>();
                var db2 = scope.ServiceProvider.GetRequiredService<SampleWebAppDb>();
                Assert.That(db1, Is.Not.Null);
                Assert.That(db2, Is.SameAs(db1));                       //check that scope is working

                var service1 = scope.ServiceProvider.GetRequiredService<ICrudServices>();
                var service2 = scope.ServiceProvider.GetRequiredService<ICrudServices>();
                Assert.That(service1, Is.Not.Null);
                Assert.That(service2, Is.Not.SameAs(service1));                       //check transient
                (service1 is CrudServices).ShouldEqual(true);
            }
        }
    }
}
