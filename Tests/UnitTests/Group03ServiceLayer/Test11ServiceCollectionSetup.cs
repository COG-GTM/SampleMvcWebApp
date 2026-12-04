#region licence
// The MIT License (MIT)
// 
// Filename: Test11ServiceCollectionSetup.cs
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
using System.Reflection;
using DataLayer.DataClasses;
using DataLayer.DataClasses.Concrete;
using DataLayer.Startup;
using GenericServices;
using GenericServices.PublicButHidden;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ServiceLayer.PostServices;
using ServiceLayer.Startup;
using Tests.Helpers;

namespace Tests.UnitTests.Group03ServiceLayer
{
    [TestFixture]
    public class Test11ServiceCollectionSetup
    {

        [OneTimeSetUp]
        public void FixtureSetUp()
        {
            using (var db = TestDb.CreateContext())
            {
                DataLayerInitialise.InitialiseThis(db, true);
                DataLayerInitialise.ResetBlogs(db, TestDataSelection.Small);
            }
        }


        //-------------------------------------
        //DataLayer

        [Test]
        public void CheckSetupDbContextLifetimeScopeItems()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddDataLayer(TestDb.ConnectionString);
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var instance1 = scope.ServiceProvider.GetService<SampleWebAppDb>();
                var instance2 = scope.ServiceProvider.GetService<SampleWebAppDb>();
                ClassicAssert.NotNull(instance1);
                instance1.Database.GetDbConnection().Database.ShouldEqual(TestDb.DatabaseName);
                ClassicAssert.AreSame(instance1, instance2);                       //check that the scope is working
            }
        }


        //---------------------------------------------
        //ServiceLayer, which also resolves DataLayer

        [Test]
        public void Test10ServiceSetupServiceLayer()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddServiceLayer(TestDb.ConnectionString);
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            CheckExampleServicesResolve(provider);
        }


        [Test]
        public void Test15SetupServiceLayerDirectGenerics()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddServiceLayer(TestDb.ConnectionString);
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var instance = scope.ServiceProvider.GetService<ICrudServices>();
                ClassicAssert.NotNull(instance);
                (instance is CrudServices).ShouldEqual(true);
                (instance.Context is SampleWebAppDb).ShouldEqual(true);
            }
        }

        [Test]
        public void Test16UseServiceLayerDirectGenerics()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddServiceLayer(TestDb.ConnectionString);
            using var provider = services.BuildServiceProvider();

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
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Test");
                builder.UseSetting("ConnectionStrings:SampleWebAppDb", TestDb.ConnectionString);
            });

            //ATTEMPT & VERIFY
            CheckExampleServicesResolve(factory.Services);
            using (var scope = factory.Services.CreateScope())
            {
                foreach (var controllerType in typeof(Program).Assembly.GetTypes()
                             .Where(x => typeof(Controller).IsAssignableFrom(x) && !x.IsAbstract))
                {
                    var controller = ActivatorUtilities.CreateInstance(scope.ServiceProvider, controllerType);
                    ClassicAssert.NotNull(controller, controllerType.Name);
                }
            }
        }

        [Test]
        public void Test21AddServiceLayerResolvesEveryServiceControllersUse()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddServiceLayer(TestDb.ConnectionString);
            using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
            var controllerTypes = typeof(Program).Assembly.GetTypes()
                .Where(x => typeof(Controller).IsAssignableFrom(x) && !x.IsAbstract).ToList();
            var serviceTypes = controllerTypes
                .SelectMany(x => x.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .SelectMany(x => x.GetParameters())
                .Where(x => x.GetCustomAttribute<FromServicesAttribute>() != null)
                .Select(x => x.ParameterType)
                .Concat(controllerTypes.SelectMany(x => x.GetConstructors()).SelectMany(x => x.GetParameters()).Select(x => x.ParameterType))
                .Distinct().ToList();

            //VERIFY
            CollectionAssert.IsSupersetOf(serviceTypes, new[]
            {
                typeof(ICrudServices), typeof(ICrudServicesAsync), typeof(IDetailPostService),
                typeof(IDetailPostServiceAsync), typeof(SampleWebAppDb)
            });
            using (var scope = provider.CreateScope())
                foreach (var serviceType in serviceTypes)
                    ClassicAssert.NotNull(scope.ServiceProvider.GetService(serviceType), serviceType.Name);
        }

        //-------------------------------------------------------
        //private helper

        private static void CheckExampleServicesResolve(IServiceProvider provider)
        {
            using (var scope = provider.CreateScope())
            {
                //DataLayer
                var db1 = scope.ServiceProvider.GetService<SampleWebAppDb>();
                var db2 = scope.ServiceProvider.GetService<SampleWebAppDb>();
                ClassicAssert.NotNull(db1);
                ClassicAssert.AreSame(db1, db2);                       //check that the scope is working
                db1.Database.GetDbConnection().Database.ShouldEqual(TestDb.DatabaseName);

                //ServiceLayer
                var service1 = scope.ServiceProvider.GetService<ICrudServices>();
                ClassicAssert.NotNull(service1);
                (service1 is CrudServices).ShouldEqual(true);
                ClassicAssert.AreSame(db1, service1.Context);
            }
        }
    }
}
