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
using System.Linq;
using DataLayer.DataClasses;
using DataLayer.DataClasses.Concrete;
using DataLayer.Startup;
using GenericServices;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ServiceLayer.PostServices;
using ServiceLayer.Startup;
using Tests.Helpers;

namespace Tests.UnitTests.Group03ServiceLayer
{
    [TestFixture]
    public class Test11ServiceCollection
    {

        [OneTimeSetUp]
        public void FixtureSetUp()
        {
            using (var db = new SampleWebAppDb(TestDb.Options))
            {
                DataLayerInitialise.InitialiseThis(db, true);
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
            services.AddDataLayer(TestDb.ConnectionString, false);
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            SampleWebAppDb scope1Db;
            using (var scope = provider.CreateScope())
            {
                scope1Db = scope.ServiceProvider.GetService<SampleWebAppDb>();
                var instance2 = scope.ServiceProvider.GetService<SampleWebAppDb>();
                Assert.That(scope1Db, Is.Not.Null);
                Assert.That(instance2, Is.SameAs(scope1Db));                       //check that the scope is working
            }
            using (var scope = provider.CreateScope())
                Assert.That(scope.ServiceProvider.GetService<SampleWebAppDb>(), Is.Not.SameAs(scope1Db));
        }


        //---------------------------------------------
        //ServiceLayer, which also resolves DataLayer

        [Test]
        public void Test10ServiceSetupServiceLayer()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddServiceLayer(TestDb.ConnectionString, false);
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            CheckExampleServicesResolve(provider);
        }


        [Test]
        public void Test15SetupServiceLayerCrudServices()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddServiceLayer(TestDb.ConnectionString, false);
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var instance = scope.ServiceProvider.GetService<ICrudServices>();
                Assert.That(instance, Is.Not.Null);
                (instance.Context is SampleWebAppDb).ShouldEqual(true);
                Assert.That(instance.Context, Is.SameAs(scope.ServiceProvider.GetService<SampleWebAppDb>()));
            }
        }

        [Test]
        public void Test16UseServiceLayerCrudServices()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddServiceLayer(TestDb.ConnectionString, false);
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<ICrudServices>();
                service.ReadManyNoTracked<Post>().ToList().Count.ShouldEqual(3);
                var postDtos = service.ReadManyNoTracked<SimplePostDto>().ToList();
                postDtos.Count.ShouldEqual(3);
                postDtos.All(x => !string.IsNullOrEmpty(x.BloggerName)).ShouldEqual(true);
            }
        }

        //-------------------------------------------------------
        //private helper

        private static void CheckExampleServicesResolve(ServiceProvider provider)
        {
            using (var scope = provider.CreateScope())
            {
                //DataLayer
                var db1 = scope.ServiceProvider.GetService<SampleWebAppDb>();
                var db2 = scope.ServiceProvider.GetService<SampleWebAppDb>();
                Assert.That(db1, Is.Not.Null);
                Assert.That(db2, Is.SameAs(db1));                       //check that the scope is working

                //ServiceLayer
                Assert.That(scope.ServiceProvider.GetService<ICrudServices>(), Is.Not.Null);
                Assert.That(scope.ServiceProvider.GetService<ICrudServicesAsync>(), Is.Not.Null);
                Assert.That(scope.ServiceProvider.GetService<IDetailPostService>(), Is.Not.Null);
                Assert.That(scope.ServiceProvider.GetService<IDetailPostServiceAsync>(), Is.Not.Null);
                Assert.That(scope.ServiceProvider.GetService<IDetailPostService>(),
                    Is.SameAs(scope.ServiceProvider.GetService<IDetailPostService>()));     //check scoped
            }
        }
    }
}
