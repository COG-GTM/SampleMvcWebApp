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
using Autofac;
using Autofac.Extensions.DependencyInjection;
using DataLayer.DataClasses;
using DataLayer.DataClasses.Concrete;
using DataLayer.Startup;
using GenericServices;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ServiceLayer.Startup;
using Tests.Helpers;

namespace Tests.UnitTests.Group03ServiceLayer
{
    /// <summary>
    /// The EF Core DbContext and GenericServices are registered with the ASP.NET Core DI (IServiceCollection),
    /// and the Autofac modules are added on top via Autofac.Extensions.DependencyInjection, which is how Program.cs sets things up
    /// </summary>
    [TestFixture]
    public class Test11AutoFacModules
    {

        [OneTimeSetUp]
        public void FixtureSetUp()
        {
            using (var db = TestDb.Create())
            {
                DataLayerInitialise.ResetBlogs(db, TestDataSelection.Small);
            }
        }


        //-------------------------------------
        //DataLayer

        [Test]
        public void CheckSetupDbContextLifetimeScopeItems()
        {
            //SETUP
            var builder = new ContainerBuilder();
            builder.Populate(new ServiceCollection().AddLogging().AddDataLayer(TestDb.ConnectionString, false));
            builder.RegisterModule( new DataLayerModule());
            var container = builder.Build();

            //ATTEMPT & VERIFY
            using (var lifetimeScope = container.BeginLifetimeScope())
            {
                var instance1 = lifetimeScope.Resolve<SampleWebAppDb>();
                var instance2 = lifetimeScope.Resolve<SampleWebAppDb>();
                Assert.NotNull(instance1);
                Assert.AreSame(instance1, instance2);                       //check that lifetimescope is working
            }
        }


        //---------------------------------------------
        //ServiceLayer, which also resolves DataLayer

        [Test]
        public void Test10ServiceSetupServiceLayer()
        {
            //SETUP
            var container = BuildServiceLayerContainer();

            //ATTEMPT & VERIFY
            CheckExampleServicesResolve(container);
        }


        [Test]
        public void Test15SetupServiceLayerDirectGenerics()
        {
            //SETUP
            var container = BuildServiceLayerContainer();

            //ATTEMPT & VERIFY
            using (var lifetimeScope = container.BeginLifetimeScope())
            {
                var instance = lifetimeScope.Resolve<ICrudServices>();
                Assert.NotNull(instance);
                (instance.Context is SampleWebAppDb).ShouldEqual(true);
                (lifetimeScope.Resolve<ICrudServicesAsync>().Context is SampleWebAppDb).ShouldEqual(true);
            }
        }

        [Test]
        public void Test16UseServiceLayerDirectGenerics()
        {
            //SETUP
            var container = BuildServiceLayerContainer();

            //ATTEMPT & VERIFY
            using (var lifetimeScope = container.BeginLifetimeScope())
            {
                var service = lifetimeScope.Resolve<ICrudServices>();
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
            using (var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
                       builder.UseSetting("ConnectionStrings:" + SampleWebAppDb.NameOfConnectionString, TestDb.ConnectionString)))
            {
                //ATTEMPT & VERIFY
                using (var scope = factory.Services.CreateScope())
                {
                    var db1 = scope.ServiceProvider.GetRequiredService<SampleWebAppDb>();
                    var db2 = scope.ServiceProvider.GetRequiredService<SampleWebAppDb>();
                    Assert.AreSame(db1, db2);                       //check that the scope is working
                    var service = scope.ServiceProvider.GetRequiredService<ICrudServices>();
                    Assert.AreSame(db1, service.Context);
                    (scope.ServiceProvider is AutofacServiceProvider).ShouldEqual(true);
                }
            }
        }

        //-------------------------------------------------------
        //private helper

        private static IContainer BuildServiceLayerContainer()
        {
            var builder = new ContainerBuilder();
            builder.Populate(TestDb.ServiceLayerServices());
            builder.RegisterModule(new ServiceLayerModule());
            return builder.Build();
        }

        private static void CheckExampleServicesResolve(IContainer container)
        {
            using (var lifetimeScope = container.BeginLifetimeScope())
            {
                //DataLayer
                var db1 = lifetimeScope.Resolve<SampleWebAppDb>();
                var db2 = lifetimeScope.Resolve<SampleWebAppDb>();
                Assert.NotNull(db1);
                Assert.AreSame(db1, db2);                       //check that lifetimescope is working

                //ServiceLayer
                var service1 = lifetimeScope.Resolve<ICrudServices>();
                var service2 = lifetimeScope.Resolve<ICrudServices>();
                Assert.NotNull(service1);
                Assert.AreSame(db1, service1.Context);                       //uses the scoped DbContext
                Assert.AreSame(service1.Context, service2.Context);
            }
        }
    }
}
