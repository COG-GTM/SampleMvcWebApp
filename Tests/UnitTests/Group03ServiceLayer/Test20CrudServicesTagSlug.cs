#region licence
// The MIT License (MIT)
// 
// Filename: Test20CrudServicesTagSlug.cs
// Date Created: 2026/12/04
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
using System.Threading.Tasks;
using DataLayer.DataClasses.Concrete;
using DataLayer.Startup;
using GenericServices;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using SampleWebApp.Infrastructure;
using ServiceLayer.Startup;
using Tests.Helpers;

namespace Tests.UnitTests.Group03ServiceLayer
{
    class Test20CrudServicesTagSlug
    {
        private ServiceProvider _provider;

        [OneTimeSetUp]
        public void FixtureSetUp()
        {
            _provider = new ServiceCollection().AddServiceLayer(TestDb.ConnectionString).BuildServiceProvider();
            using (var db = TestDb.CreateContext())
                DataLayerInitialise.InitialiseThis(db, true);
        }

        [OneTimeTearDown]
        public void FixtureTearDown()
        {
            _provider.Dispose();
        }

        [SetUp]
        public void SetUp()
        {
            using (var db = TestDb.CreateContext())
                DataLayerInitialise.ResetBlogs(db, TestDataSelection.Small);
        }

        [Test]
        public void Check01CreateTagOk()
        {
            using (var scope = _provider.CreateScope())
            {
                //SETUP
                var service = scope.ServiceProvider.GetRequiredService<ICrudServices>();
                var numTags = service.ReadManyNoTracked<Tag>().Count();

                //ATTEMPT
                service.CreateAndSave(new Tag { Name = "New tag", Slug = "newtag" });

                //VERIFY
                service.IsValid.ShouldEqual(true, string.Join(",", service.Errors));
                service.ReadManyNoTracked<Tag>().Count().ShouldEqual(numTags + 1);
            }
        }

        [Test]
        public void Check02CreateTagDuplicateSlugFails()
        {
            using (var scope = _provider.CreateScope())
            {
                //SETUP
                var service = scope.ServiceProvider.GetRequiredService<ICrudServices>();
                var existingTag = service.ReadManyNoTracked<Tag>().OrderBy(x => x.TagId).First();
                var numTags = service.ReadManyNoTracked<Tag>().Count();

                //ATTEMPT
                service.CreateAndSave(new Tag { Name = "Duplicate", Slug = existingTag.Slug });

                //VERIFY
                service.IsValid.ShouldEqual(false);
                service.Errors.Count.ShouldEqual(1);
                service.Errors[0].ErrorResult.ErrorMessage.ShouldEqual("The Slug on tag 'Duplicate' must be unique and is already being used.");
                CollectionAssert.AreEqual(new[] { "Slug" }, service.Errors[0].ErrorResult.MemberNames);
                service.Context.ChangeTracker.Clear();
                service.ReadManyNoTracked<Tag>().Count().ShouldEqual(numTags);
            }
        }

        [Test]
        public async Task Check03CreateTagDuplicateSlugFailsAsync()
        {
            using (var scope = _provider.CreateScope())
            {
                //SETUP
                var service = scope.ServiceProvider.GetRequiredService<ICrudServicesAsync>();
                var existingTag = service.ReadManyNoTracked<Tag>().OrderBy(x => x.TagId).First();

                //ATTEMPT
                await service.CreateAndSaveAsync(new Tag { Name = "Duplicate", Slug = existingTag.Slug });

                //VERIFY
                service.IsValid.ShouldEqual(false);
                service.Errors.Count.ShouldEqual(1);
                service.Errors[0].ErrorResult.ErrorMessage.ShouldEqual("The Slug on tag 'Duplicate' must be unique and is already being used.");
            }
        }

        [Test]
        public void Check05UpdateTagSameSlugOk()
        {
            using (var scope = _provider.CreateScope())
            {
                //SETUP
                var service = scope.ServiceProvider.GetRequiredService<ICrudServices>();
                var existingTag = service.ReadManyNoTracked<Tag>().OrderBy(x => x.TagId).First();

                //ATTEMPT
                service.UpdateAndSave(new Tag { TagId = existingTag.TagId, Name = "Renamed", Slug = existingTag.Slug });

                //VERIFY
                service.IsValid.ShouldEqual(true, string.Join(",", service.Errors));
                service.ReadManyNoTracked<Tag>().Single(x => x.TagId == existingTag.TagId).Name.ShouldEqual("Renamed");
            }
        }

        [Test]
        public void Check06UpdateTagDuplicateSlugFails()
        {
            using (var scope = _provider.CreateScope())
            {
                //SETUP
                var service = scope.ServiceProvider.GetRequiredService<ICrudServices>();
                var tags = service.ReadManyNoTracked<Tag>().OrderBy(x => x.TagId).Take(2).ToList();

                //ATTEMPT
                var tagToUpdate = new Tag { TagId = tags[1].TagId, Name = tags[1].Name, Slug = tags[0].Slug };
                service.UpdateAndSave(tagToUpdate);

                //VERIFY
                service.IsValid.ShouldEqual(false);
                service.Errors.Count.ShouldEqual(1);
                service.Errors[0].ErrorResult.ErrorMessage.ShouldEqual(
                    string.Format("The Slug on tag '{0}' must be unique and is already being used.", tags[1].Name));
                CollectionAssert.AreEqual(new[] { "Slug" }, service.Errors[0].ErrorResult.MemberNames);

                var modelState = new ModelStateDictionary();
                service.CopyErrorsToModelState(modelState, tagToUpdate);
                modelState["Slug"].Errors.Single().ErrorMessage.ShouldEqual(service.Errors[0].ErrorResult.ErrorMessage);

                service.Context.ChangeTracker.Clear();
                service.ReadManyNoTracked<Tag>().Single(x => x.TagId == tags[1].TagId).Slug.ShouldEqual(tags[1].Slug);
            }
        }
    }
}
