#region licence
// The MIT License (MIT)
// 
// Filename: Test20DetailPostService.cs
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
using System.Threading.Tasks;
using DataLayer.Startup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ServiceLayer.PostServices;
using Tests.Helpers;

namespace Tests.UnitTests.Group03ServiceLayer
{
    class Test20DetailPostService
    {
        private ServiceProvider _provider;
        private IServiceScope _scope;

        [OneTimeSetUp]
        public void FixtureSetUp()
        {
            _provider = TestDb.BuildServiceProvider();
        }

        [OneTimeTearDown]
        public void FixtureTearDown()
        {
            _provider.Dispose();
        }

        [SetUp]
        public void SetUp()
        {
            TestDb.InitialiseAndReset(TestDataSelection.Small);
            _scope = _provider.CreateScope();
        }

        [TearDown]
        public void TearDown()
        {
            _scope.Dispose();
        }

        private void FillInValidPost(DetailPostDto dto)
        {
            dto.Title = "A new post";
            dto.Content = "a few simple words.";
            dto.Bloggers.SelectedValue = dto.Bloggers.KeyValueList.Last().Value;
            dto.UserChosenTags.FinalSelection = new[] { dto.UserChosenTags.AllPossibleOptions.First().Value.ToString("D") };
        }

        [Test]
        public void Check01GetNewSetsUpLists()
        {
            //SETUP
            var service = _scope.ServiceProvider.GetRequiredService<IDetailPostService>();

            //ATTEMPT
            var dto = service.GetNew();

            //VERIFY
            dto.Bloggers.KeyValueList.Count.ShouldEqual(3);
            dto.Bloggers.KeyValueList.First().Key.ShouldEqual("--- choose blogger ---");
            dto.UserChosenTags.AllPossibleOptions.Count.ShouldEqual(3);
            dto.UserChosenTags.InitialSelection.Count.ShouldEqual(0);
        }

        [Test]
        public void Check05CreateOk()
        {
            //SETUP
            var service = _scope.ServiceProvider.GetRequiredService<IDetailPostService>();
            var dto = service.GetNew();
            FillInValidPost(dto);
            using var db = TestDb.CreateDb();
            var snap = new DbSnapShot(db);

            //ATTEMPT
            var status = service.Create(dto);

            //VERIFY
            status.IsValid.ShouldEqual(true, status.GetAllErrors());
            status.Message.ShouldEqual("Successfully created a Post");
            snap.CheckSnapShot(db, 1, 1);
        }

        [Test]
        public void Check06CreateNoBloggerError()
        {
            //SETUP
            var service = _scope.ServiceProvider.GetRequiredService<IDetailPostService>();
            var dto = service.GetNew();
            FillInValidPost(dto);
            dto.Bloggers.SelectedValue = null;

            //ATTEMPT
            var status = service.Create(dto);

            //VERIFY
            status.IsValid.ShouldEqual(false);
            status.Errors.Count.ShouldEqual(1);
            status.Errors[0].ErrorResult.ErrorMessage.ShouldEqual("The blogger was not selected. You must do that before the post can be saved.");
            status.Errors[0].ErrorResult.MemberNames.Single().ShouldEqual("Bloggers");
        }

        [Test]
        public void Check07CreateTitleError()
        {
            //SETUP
            var service = _scope.ServiceProvider.GetRequiredService<IDetailPostService>();
            var dto = service.GetNew();
            FillInValidPost(dto);
            dto.Title = "Test post!";

            //ATTEMPT
            var status = service.Create(dto);

            //VERIFY
            status.IsValid.ShouldEqual(false);
            status.Errors.Count.ShouldEqual(1);
            status.Errors[0].ErrorResult.ErrorMessage.ShouldEqual("Sorry, but you can't get too excited and include a ! in the title.");
            status.Errors[0].ErrorResult.MemberNames.Single().ShouldEqual("Title");
        }

        [Test]
        public void Check10GetForEditNotFound()
        {
            //SETUP
            var service = _scope.ServiceProvider.GetRequiredService<IDetailPostService>();

            //ATTEMPT
            var dto = service.GetForEdit(-1);

            //VERIFY
            Assert.That(dto, Is.Null);
        }

        [Test]
        public void Check11UpdateOk()
        {
            //SETUP
            var service = _scope.ServiceProvider.GetRequiredService<IDetailPostService>();
            using var db = TestDb.CreateDb();
            var postId = db.Posts.OrderBy(x => x.PostId).First().PostId;
            var dto = service.GetForEdit(postId);

            //ATTEMPT
            dto.Title = "An updated title";
            var status = service.Update(dto);

            //VERIFY
            status.IsValid.ShouldEqual(true, status.GetAllErrors());
            status.Message.ShouldEqual("Successfully updated the Post");
            db.Posts.AsNoTracking().Single(x => x.PostId == postId).Title.ShouldEqual("An updated title");
        }

        [Test]
        public async Task Check20CreateAsyncOk()
        {
            //SETUP
            var service = _scope.ServiceProvider.GetRequiredService<IDetailPostServiceAsync>();
            var dto = await service.GetNewAsync();
            dto.Title = "A new post";
            dto.Content = "a few simple words.";
            dto.Bloggers.SelectedValue = dto.Bloggers.KeyValueList.Last().Value;
            dto.UserChosenTags.FinalSelection = new[] { dto.UserChosenTags.AllPossibleOptions.First().Value.ToString("D") };
            using var db = TestDb.CreateDb();
            var snap = new DbSnapShot(db);

            //ATTEMPT
            var status = await service.CreateAsync(dto);

            //VERIFY
            status.IsValid.ShouldEqual(true, status.GetAllErrors());
            snap.CheckSnapShot(db, 1, 1);
        }
    }
}
