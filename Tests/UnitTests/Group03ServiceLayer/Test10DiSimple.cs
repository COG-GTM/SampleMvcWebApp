#region licence
// The MIT License (MIT)
// 
// Filename: Test10DiSimple.cs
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
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Tests.DependencyItems;
using Tests.Helpers;

namespace Tests.UnitTests.Group03ServiceLayer
{
    class Test10DiSimple
    {

        [Test]
        public void Test01ServiceCollectionSimple()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddTransient<ISimpleClass, SimpleClass>();
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var instance = scope.ServiceProvider.GetService<ISimpleClass>();
                ClassicAssert.NotNull(instance);
                (instance is SimpleClass).ShouldEqual(true);
            }

        }

        [Test]
        public void Test02ServiceCollectionTransient()
        {
            //Setup
            var services = new ServiceCollection();
            services.AddTransient<ISimpleClass, SimpleClass>();
            using var provider = services.BuildServiceProvider();

            //Attempt
            ISimpleClass instance1;
            using (var scope = provider.CreateScope())
                instance1 = scope.ServiceProvider.GetService<ISimpleClass>();
            ISimpleClass instance2;
            using (var scope = provider.CreateScope())
                instance2 = scope.ServiceProvider.GetService<ISimpleClass>();

            //Verify
            ClassicAssert.NotNull(instance1);
            ClassicAssert.NotNull(instance2);
            ClassicAssert.AreNotSame(instance1, instance2);

        }


        [Test]
        public void Test03ServiceCollectionSingle()
        {
            //Setup
            var services = new ServiceCollection();
            services.AddSingleton<ISimpleClass, SimpleClass>();
            using var provider = services.BuildServiceProvider();

            //Attempt
            ISimpleClass instance1;
            using (var scope = provider.CreateScope())
                instance1 = scope.ServiceProvider.GetService<ISimpleClass>();
            ISimpleClass instance2;
            using (var scope = provider.CreateScope())
                instance2 = scope.ServiceProvider.GetService<ISimpleClass>();

            //Verify
            ClassicAssert.NotNull(instance1);
            ClassicAssert.NotNull(instance2);
            ClassicAssert.AreSame(instance1, instance2);

        }

        [Test]
        public void Test04ServiceCollectionScoped()
        {
            //Setup
            var services = new ServiceCollection();
            services.AddScoped<ISimpleClass, SimpleClass>();
            using var provider = services.BuildServiceProvider();

            //Attempt and VERIFY
            ISimpleClass scope1Instance1;
            ISimpleClass scope1Instance2;
            using (var scope = provider.CreateScope())
            {
                scope1Instance1 = scope.ServiceProvider.GetService<ISimpleClass>();
                scope1Instance2 = scope.ServiceProvider.GetService<ISimpleClass>();
                ClassicAssert.NotNull(scope1Instance1);
                ClassicAssert.NotNull(scope1Instance2);
                ClassicAssert.AreSame(scope1Instance1, scope1Instance2);
            }

            using (var scope = provider.CreateScope())
            {
                ISimpleClass scope2Instance1 = scope.ServiceProvider.GetService<ISimpleClass>();
                ClassicAssert.NotNull(scope2Instance1);
                ClassicAssert.NotNull(scope1Instance1);
                ClassicAssert.NotNull(scope1Instance2);
                ClassicAssert.AreNotSame(scope1Instance1, scope2Instance1);
                ClassicAssert.AreNotSame(scope1Instance2, scope2Instance1);
            }

        }

        //-----------------------------------------------------------
        //item with constructor param

        [Test]
        public void Test05ServiceCollectionConstructor()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddTransient<IConstructorParamClass>(sp => ActivatorUtilities.CreateInstance<ConstructorParamClass>(sp, 42));
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var instance = scope.ServiceProvider.GetService<IConstructorParamClass>();
                ClassicAssert.NotNull(instance);
                instance.MyInt.ShouldEqual(42);
            }

        }


        //-----------------------------------------------------------
        //tests on IDisposable items

        private int _numTimeDisposeCalled;

        [Test]
        public void Test15ServiceCollectionDisposeCreate()
        {
            //Setup
            var services = new ServiceCollection();
            Action checker = (() => _numTimeDisposeCalled++);
            services.AddTransient<IMyDisposableClass>(sp => new MyDisposableClass(checker));
            using var provider = services.BuildServiceProvider();

            //Attempt
            _numTimeDisposeCalled = 0;
            var mydisp = provider.GetService<IMyDisposableClass>();

            //Verify
            ClassicAssert.NotNull(mydisp);
            _numTimeDisposeCalled.ShouldEqual(0);

        }

        [Test]
        public void Test16ServiceCollectionDisposeCalled()
        {
            //Setup
            var services = new ServiceCollection();
            Action checker = (() => _numTimeDisposeCalled++);
            services.AddTransient<IMyDisposableClass>(sp => new MyDisposableClass(checker));
            using var provider = services.BuildServiceProvider();

            //Attempt
            _numTimeDisposeCalled = 0;
            using (var scope = provider.CreateScope())
            {
                var mydisp = scope.ServiceProvider.GetService<IMyDisposableClass>();
                ClassicAssert.NotNull(mydisp);
            }

            //Verify
            _numTimeDisposeCalled.ShouldEqual(1);

        }

        //--------------------------------------------------------------
        //register generic 

        [Test]
        public void Test20ServiceCollectionRegisterGeneric()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddTransient(typeof(IGenericInterface<>), typeof(GenericInterface<>));
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var instance = scope.ServiceProvider.GetService<IGenericInterface<SimpleClass>>();
                ClassicAssert.NotNull(instance);
                (instance is GenericInterface<SimpleClass>).ShouldEqual(true);
                instance.GetTypeName().ShouldEqual(typeof(SimpleClass).Name);
            }

        }

        [Test]
        public void Test21ServiceCollectionRegisterGenericAfterRegisterAssembly()
        {
            //SETUP
            var services = new ServiceCollection();
            var concreteTypes = GetType().Assembly.GetTypes()
                .Where(x => x.Namespace == typeof(SimpleClass).Namespace && x.IsClass && !x.IsAbstract && !x.IsGenericTypeDefinition);
            foreach (var concreteType in concreteTypes)
                foreach (var implementedInterface in concreteType.GetInterfaces())
                    services.AddTransient(implementedInterface, concreteType);
            services.AddTransient(typeof(IGenericInterface<>), typeof(GenericInterface<>));
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var instance = scope.ServiceProvider.GetService<IGenericInterface<SimpleClass>>();
                ClassicAssert.NotNull(instance);
                (instance is GenericInterface<SimpleClass>).ShouldEqual(true);
                instance.GetTypeName().ShouldEqual(typeof(SimpleClass).Name);
            }

        }

        //---------------------------------------------------------
        //tests on what happens if ctor is private

        [Test]
        public void Test30ServiceCollectionRegisterClassWithPrivateCtorBad()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddTransient<IClassWithPrivateCtor, ClassWithPrivateCtor>();
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var ex = Assert.Throws<InvalidOperationException>(() => scope.ServiceProvider.GetService<IClassWithPrivateCtor>());
                ex.Message.ShouldStartWith("A suitable constructor for type");
            }

        }

        [Test]
        public void Test31ServiceCollectionTryCtorWithPrivateCtorAsOptionOk()
        {
            //SETUP
            var services = new ServiceCollection();
            services.AddTransient<IClassWithPrivateCtor, ClassWithPrivateCtor>();
            services.AddTransient<IClassToTestClassWithPrivateCtor<IClassWithPrivateCtor>>(sp =>
            {
                var instance = new ClassToTestClassWithPrivateCtor<IClassWithPrivateCtor>();
                var interfaceToLookup = instance.GetType().GetGenericArguments()[0];
                var resolvedInterface = services.SingleOrDefault(x => x.ServiceType == interfaceToLookup);
                ((ISetType)instance).SetType(resolvedInterface.ImplementationType);
                return instance;
            });
            using var provider = services.BuildServiceProvider();

            //ATTEMPT & VERIFY
            using (var scope = provider.CreateScope())
            {
                var instance = scope.ServiceProvider.GetService<IClassToTestClassWithPrivateCtor<IClassWithPrivateCtor>>();
                ClassicAssert.NotNull(instance);
                (instance is ClassToTestClassWithPrivateCtor<IClassWithPrivateCtor>).ShouldEqual(true);
            }

        }
    }
}
