#region licence
// The MIT License (MIT)
// 
// Filename: Test21DetailPostService.cs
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
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ServiceLayer.PostServices;
using ServiceLayer.Startup;
using StatusGeneric;
using Tests.Helpers;

namespace Tests.UnitTests.Group03ServiceLayer
{
    class Test21DetailPostService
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

        private IStatusGeneric CreatePost(string title, string content, bool selectBlogger = true, bool selectTag = true)
        {
            using (var scope = _provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IDetailPostService>();
                var dto = service.GetNew();
                dto.Title = title;
                dto.Content = content;
                if (selectBlogger)
                    dto.Bloggers.SelectedValue = dto.Bloggers.KeyValueList.Last().Value;
                if (selectTag)
                    dto.UserChosenTags.FinalSelection = new[] { dto.UserChosenTags.AllPossibleOptions.First().Value.ToString("D") };
                return service.Create(dto);
            }
        }

        private static void CheckSingleError(IStatusGeneric status, string expectedMessage, string expectedMemberName)
        {
            status.IsValid.ShouldEqual(false);
            status.Errors.Count.ShouldEqual(1, string.Join(",", status.Errors));
            status.Errors[0].ErrorResult.ErrorMessage.ShouldEqual(expectedMessage);
            CollectionAssert.AreEqual(expectedMemberName == null ? new string[0] : new[] { expectedMemberName },
                status.Errors[0].ErrorResult.MemberNames);
        }

        [Test]
        public void Check01GetNewHasBloggersAndTags()
        {
            using (var scope = _provider.CreateScope())
            {
                //ATTEMPT
                var dto = scope.ServiceProvider.GetRequiredService<IDetailPostService>().GetNew();

                //VERIFY
                dto.Bloggers.KeyValueList.Count(x => x.Value != null).ShouldEqual(2);
                dto.UserChosenTags.AllPossibleOptions.Count.ShouldEqual(3);
            }
        }

        [Test]
        public void Check02CreatePostOk()
        {
            using var checkDb = TestDb.CreateContext();
            //SETUP
            var numPosts = checkDb.Posts.Count();

            //ATTEMPT
            var status = CreatePost("A good title", "Some good content");

            //VERIFY
            status.IsValid.ShouldEqual(true, string.Join(",", status.Errors));
            status.Message.ShouldEqual("Successfully created a Post");
            checkDb.Posts.Count().ShouldEqual(numPosts + 1);
        }

        [Test]
        public async Task Check22UpdatePostAsyncOk()
        {
            using (var scope = _provider.CreateScope())
            {
                //SETUP
                var service = scope.ServiceProvider.GetRequiredService<IDetailPostServiceAsync>();
                var db = scope.ServiceProvider.GetRequiredService<DataLayer.DataClasses.SampleWebAppDb>();
                var postId = db.Posts.OrderBy(x => x.PostId).First().PostId;
                var dto = await service.GetForEditAsync(postId);
                var allTagIds = dto.UserChosenTags.AllPossibleOptions.Select(x => x.Value.ToString("D")).ToArray();

                //ATTEMPT
                dto.Title = "Updated async title";
                dto.UserChosenTags.FinalSelection = allTagIds;
                var status = await service.UpdateAsync(dto);

                //VERIFY
                status.IsValid.ShouldEqual(true, string.Join(",", status.Errors));
                using (var checkDb = TestDb.CreateContext())
                {
                    var post = checkDb.Posts.Include(x => x.Tags).Single(x => x.PostId == postId);
                    post.Title.ShouldEqual("Updated async title");
                    post.Tags.Count.ShouldEqual(allTagIds.Length);
                }
            }
        }

        [Test]
        public async Task Check23UpdatePostAsyncTitleExclamationFailsAndResetDtoKeepsSelections()
        {
            using (var scope = _provider.CreateScope())
            {
                //SETUP
                var service = scope.ServiceProvider.GetRequiredService<IDetailPostServiceAsync>();
                var db = scope.ServiceProvider.GetRequiredService<DataLayer.DataClasses.SampleWebAppDb>();
                var original = db.Posts.AsNoTracking().Include(x => x.Tags).OrderBy(x => x.PostId).First();
                var originalTagIds = original.Tags.Select(x => x.TagId).OrderBy(x => x).ToList();
                var dto = await service.GetForEditAsync(original.PostId);
                var chosenTag = dto.UserChosenTags.AllPossibleOptions.Last().Value.ToString("D");
                dto.UserChosenTags.FinalSelection = new[] { chosenTag };

                //ATTEMPT
                dto.Title = "Bad title!";
                var status = await service.UpdateAsync(dto);
                var reset = await service.ResetDtoAsync(dto);

                //VERIFY
                CheckSingleError(status, "Sorry, but you can't get too excited and include a ! in the title.", "Title");
                db.ChangeTracker.Entries().Any().ShouldEqual(false);
                using (var checkDb = TestDb.CreateContext())
                {
                    var stored = checkDb.Posts.Include(x => x.Tags).Single(x => x.PostId == original.PostId);
                    stored.Title.ShouldEqual(original.Title);
                    CollectionAssert.AreEqual(originalTagIds, stored.Tags.Select(x => x.TagId).OrderBy(x => x));
                }
                reset.Title.ShouldEqual("Bad title!");
                CollectionAssert.AreEqual(new[] { chosenTag }, reset.UserChosenTags.FinalSelection);
                CollectionAssert.IsNotEmpty(reset.UserChosenTags.AllPossibleOptions);
                CollectionAssert.IsNotEmpty(reset.Bloggers.KeyValueList);
            }
        }

        [Test]
        public void Check03CreatePostNoBloggerFails()
        {
            using var checkDb = TestDb.CreateContext();
            var numPosts = checkDb.Posts.Count();
            CheckSingleError(CreatePost("A good title", "Some good content", selectBlogger: false),
                "The blogger was not selected. You must do that before the post can be saved.", "Bloggers");
            checkDb.Posts.Count().ShouldEqual(numPosts);
        }

        [Test]
        public void Check04CreatePostNoTagsFails()
        {
            using var checkDb = TestDb.CreateContext();
            var numPosts = checkDb.Posts.Count();
            CheckSingleError(CreatePost("A good title", "Some good content", selectTag: false),
                "You must select at least one tag for the post.", "UserChosenTags");
            checkDb.Posts.Count().ShouldEqual(numPosts);
        }

        [Test]
        public void Check05CreatePostTitleExclamationFails()
        {
            using var checkDb = TestDb.CreateContext();
            var numPosts = checkDb.Posts.Count();
            CheckSingleError(CreatePost("A title!", "Some good content"),
                "Sorry, but you can't get too excited and include a ! in the title.", "Title");
            checkDb.Posts.Count().ShouldEqual(numPosts);
        }

        [Test]
        public void Check06CreatePostTitleQuestionFails()
        {
            CheckSingleError(CreatePost("A title?", "Some good content"),
                "Sorry, but you can't ask a question, i.e. the title can't end with '?'.", "Title");
        }

        [Test]
        public void Check07CreatePostTitleTooShortFails()
        {
            var status = CreatePost("A", "Some good content");
            status.IsValid.ShouldEqual(false);
            status.Errors.Any(x => x.ErrorResult.MemberNames.Contains("Title")).ShouldEqual(true);
        }

        [TestCase("sheep")]
        [TestCase("lamb")]
        [TestCase("cow")]
        [TestCase("calf")]
        public void Check08CreatePostContentAnimalFails(string animal)
        {
            CheckSingleError(CreatePost("A good title", "I have a " + animal + "."),
                string.Format("Sorry. Not allowed to end a sentance with '{0}'.", animal), null);
        }

        [Test]
        public void Check10UpdatePostOk()
        {
            using (var scope = _provider.CreateScope())
            {
                //SETUP
                var service = scope.ServiceProvider.GetRequiredService<IDetailPostService>();
                var db = scope.ServiceProvider.GetRequiredService<DataLayer.DataClasses.SampleWebAppDb>();
                var postId = db.Posts.OrderBy(x => x.PostId).First().PostId;
                var dto = service.GetForEdit(postId);
                var allTagIds = dto.UserChosenTags.AllPossibleOptions.Select(x => x.Value.ToString("D")).ToArray();

                //ATTEMPT
                dto.Title = "Updated title";
                dto.UserChosenTags.FinalSelection = allTagIds;
                var status = service.Update(dto);

                //VERIFY
                status.IsValid.ShouldEqual(true, string.Join(",", status.Errors));
                status.Message.ShouldEqual("Successfully updated the Post");
                using (var checkDb = TestDb.CreateContext())
                {
                    var post = checkDb.Posts.Include(x => x.Tags).Single(x => x.PostId == postId);
                    post.Title.ShouldEqual("Updated title");
                    post.Tags.Count.ShouldEqual(allTagIds.Length);
                }
            }
        }

        [Test]
        public void Check11UpdatePostTitleExclamationFails()
        {
            using (var scope = _provider.CreateScope())
            {
                //SETUP
                var service = scope.ServiceProvider.GetRequiredService<IDetailPostService>();
                var db = scope.ServiceProvider.GetRequiredService<DataLayer.DataClasses.SampleWebAppDb>();
                var original = db.Posts.AsNoTracking().OrderBy(x => x.PostId).First();
                var dto = service.GetForEdit(original.PostId);
                dto.UserChosenTags.FinalSelection = dto.UserChosenTags.InitialSelection.Select(x => x.Value.ToString("D")).ToArray();

                //ATTEMPT
                dto.Title = "Bad title!";
                var status = service.Update(dto);

                //VERIFY
                CheckSingleError(status, "Sorry, but you can't get too excited and include a ! in the title.", "Title");
                db.ChangeTracker.Entries().Any().ShouldEqual(false);
                using (var checkDb = TestDb.CreateContext())
                    checkDb.Posts.Single(x => x.PostId == original.PostId).Title.ShouldEqual(original.Title);
            }
        }

        [Test]
        public void Check12UpdatePostNoTagsFails()
        {
            using (var scope = _provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IDetailPostService>();
                var db = scope.ServiceProvider.GetRequiredService<DataLayer.DataClasses.SampleWebAppDb>();
                var dto = service.GetForEdit(db.Posts.OrderBy(x => x.PostId).First().PostId);
                dto.UserChosenTags.FinalSelection = new string[0];

                CheckSingleError(service.Update(dto), "You must select at least one tag for the post.", "UserChosenTags");
            }
        }

        [Test]
        public void Check13ResetDtoKeepsSelections()
        {
            using (var scope = _provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IDetailPostService>();
                var dto = service.GetNew();
                var blogger = dto.Bloggers.KeyValueList.Last().Value;
                var tag = dto.UserChosenTags.AllPossibleOptions.First().Value.ToString("D");
                dto.Bloggers.SelectedValue = blogger;
                dto.UserChosenTags.FinalSelection = new[] { tag };

                var reset = service.ResetDto(dto);

                reset.Bloggers.SelectedValue.ShouldEqual(blogger);
                CollectionAssert.AreEqual(new[] { tag }, reset.UserChosenTags.FinalSelection);
                reset.UserChosenTags.AllPossibleOptions.Count.ShouldEqual(3);
            }
        }

        [Test]
        public async Task Check20CreatePostAsyncTitleExclamationFails()
        {
            using (var scope = _provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IDetailPostServiceAsync>();
                var dto = await service.GetNewAsync();
                dto.Title = "A title!";
                dto.Content = "Some good content";
                dto.Bloggers.SelectedValue = dto.Bloggers.KeyValueList.Last().Value;
                dto.UserChosenTags.FinalSelection = new[] { dto.UserChosenTags.AllPossibleOptions.First().Value.ToString("D") };

                CheckSingleError(await service.CreateAsync(dto),
                    "Sorry, but you can't get too excited and include a ! in the title.", "Title");
            }
        }

        [Test]
        public async Task Check21CreatePostAsyncOk()
        {
            using var checkDb = TestDb.CreateContext();
            var numPosts = checkDb.Posts.Count();
            using (var scope = _provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IDetailPostServiceAsync>();
                var dto = await service.GetNewAsync();
                dto.Title = "A good title";
                dto.Content = "Some good content";
                dto.Bloggers.SelectedValue = dto.Bloggers.KeyValueList.Last().Value;
                dto.UserChosenTags.FinalSelection = new[] { dto.UserChosenTags.AllPossibleOptions.First().Value.ToString("D") };

                var status = await service.CreateAsync(dto);
                status.IsValid.ShouldEqual(true, string.Join(",", status.Errors));
            }
            checkDb.Posts.Count().ShouldEqual(numPosts + 1);
        }
    }
}
