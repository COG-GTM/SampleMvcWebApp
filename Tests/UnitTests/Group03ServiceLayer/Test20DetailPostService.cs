#region licence
// The MIT License (MIT)
// 
// Filename: Test20DetailPostService.cs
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
using System.Linq;
using System.Threading.Tasks;
using DataLayer.DataClasses;
using DataLayer.Startup;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using ServiceLayer.PostServices;
using Tests.Helpers;

namespace Tests.UnitTests.Group03ServiceLayer
{
    class Test20DetailPostService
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

        [TestCase(null, "1", "The blogger was not selected. You must do that before the post can be saved.", "Bloggers")]
        [TestCase("-1", "1", "Could not find the blogger you selected. Did another user delete it?", "Bloggers")]
        [TestCase("1", null, "You must select at least one tag for the post.", "UserChosenTags")]
        [TestCase("1", "-1", "Could not find one of the tags. Did another user delete it?", "UserChosenTags")]
        public void Check01CreateErrors(string blogId, string tagId, string expectedError, string expectedMember)
        {
            using (var db = new SampleWebAppDb(TestDb.Options))
            {
                //SETUP
                var snap = new DbSnapShot(db);
                var service = new DetailPostService(db);
                var dto = service.GetCreateDto();
                dto.Title = "New post";
                dto.Content = "Some content";
                dto.Bloggers.SelectedValue = blogId == "1" ? db.Blogs.First().BlogId.ToString() : blogId;
                dto.UserChosenTags.FinalSelection = tagId == null ? null : new[] { tagId == "1" ? db.Tags.First().TagId.ToString() : tagId };

                //ATTEMPT
                var status = service.Create(dto);

                //VERIFY
                status.IsValid.ShouldEqual(false);
                status.Errors.Count.ShouldEqual(1);
                status.Errors[0].ErrorResult.ErrorMessage.ShouldEqual(expectedError);
                Assert.That(status.Errors[0].ErrorResult.MemberNames, Is.EqualTo(new[] { expectedMember }));
                snap.CheckSnapShot(db);
            }
        }

        [Test]
        public void Check02CreateValidationErrorFromDataLayer()
        {
            using (var db = new SampleWebAppDb(TestDb.Options))
            {
                //SETUP
                var snap = new DbSnapShot(db);
                var service = new DetailPostService(db);
                var dto = service.GetCreateDto();
                dto.Title = "No question marks?";
                dto.Content = "Some content";
                dto.Bloggers.SelectedValue = db.Blogs.First().BlogId.ToString();
                dto.UserChosenTags.FinalSelection = new[] { db.Tags.First().TagId.ToString() };

                //ATTEMPT
                var status = service.Create(dto);

                //VERIFY
                status.IsValid.ShouldEqual(false);
                status.Errors.Count.ShouldEqual(1);
                status.Errors[0].ErrorResult.ErrorMessage.ShouldEqual("Sorry, but you can't ask a question, i.e. the title can't end with '?'.");
                snap.CheckSnapShot(db);
            }
        }

        [Test]
        public void Check03CreateOk()
        {
            using (var db = new SampleWebAppDb(TestDb.Options))
            {
                //SETUP
                var snap = new DbSnapShot(db);
                var service = new DetailPostService(db);
                var dto = service.GetCreateDto();
                dto.Title = "New post";
                dto.Content = "Some content";
                dto.Bloggers.SelectedValue = db.Blogs.First().BlogId.ToString();
                dto.UserChosenTags.FinalSelection = db.Tags.Take(2).Select(x => x.TagId.ToString()).ToArray();

                //ATTEMPT
                var status = service.Create(dto);

                //VERIFY
                status.IsValid.ShouldEqual(true, status.GetAllErrors());
                status.Message.ShouldEqual("Successfully created a Post");
                snap.CheckSnapShot(db, 1, 2);
                dto.PostId.ShouldNotEqual(0);
            }
        }

        [Test]
        public void Check10UpdatePostNotFound()
        {
            using (var db = new SampleWebAppDb(TestDb.Options))
            {
                //SETUP
                var service = new DetailPostService(db);
                var dto = service.GetCreateDto();
                dto.PostId = -1;

                //ATTEMPT
                var status = service.Update(dto);

                //VERIFY
                status.IsValid.ShouldEqual(false);
                status.Errors.Count.ShouldEqual(1);
                status.Errors[0].ErrorResult.ErrorMessage.ShouldEqual("Sorry, I could not find the Post you were looking for.");
            }
        }

        [TestCase(null, "1", "The blogger was not selected. You must do that before the post can be saved.")]
        [TestCase("-1", "1", "Could not find the blogger you selected. Did another user delete it?")]
        [TestCase("1", null, "You must select at least one tag for the post.")]
        [TestCase("1", "-1", "Could not find one of the tags. Did another user delete it?")]
        public void Check11UpdateErrors(string blogId, string tagId, string expectedError)
        {
            using (var db = new SampleWebAppDb(TestDb.Options))
            {
                //SETUP
                var service = new DetailPostService(db);
                var originalPost = db.Posts.AsNoTracking().OrderBy(x => x.PostId).First();
                var dto = service.GetDetail(originalPost.PostId);
                dto.Title = "Changed title";
                dto.Bloggers.SelectedValue = blogId == "1" ? dto.BlogId.ToString() : blogId;
                dto.UserChosenTags.FinalSelection = tagId == null ? null : new[] { tagId == "1" ? db.Tags.First().TagId.ToString() : tagId };

                //ATTEMPT
                var status = service.Update(dto);

                //VERIFY
                status.IsValid.ShouldEqual(false);
                status.Errors.Count.ShouldEqual(1);
                status.Errors[0].ErrorResult.ErrorMessage.ShouldEqual(expectedError);
                db.Posts.AsNoTracking().Single(x => x.PostId == originalPost.PostId).Title.ShouldEqual(originalPost.Title);
            }
        }

        [Test]
        public void Check12UpdateOk()
        {
            using (var db = new SampleWebAppDb(TestDb.Options))
            {
                //SETUP
                var service = new DetailPostService(db);
                var postId = db.Posts.AsNoTracking().OrderBy(x => x.PostId).First().PostId;
                var dto = service.GetDetail(postId);
                var newTitle = "Updated title " + System.Guid.NewGuid().ToString("N");
                dto.Title = newTitle;
                dto.Bloggers.SelectedValue = dto.BlogId.ToString();
                dto.UserChosenTags.FinalSelection = new[] { db.Tags.OrderBy(x => x.TagId).Last().TagId.ToString() };

                //ATTEMPT
                var status = service.Update(dto);

                //VERIFY
                status.IsValid.ShouldEqual(true, status.GetAllErrors());
                status.Message.ShouldEqual("Successfully updated the Post");
                var post = db.Posts.AsNoTracking().Include(x => x.Tags).Single(x => x.PostId == postId);
                post.Title.ShouldEqual(newTitle);
                post.Tags.Count.ShouldEqual(1);
            }
        }

        //-------------------------------------------------
        //async

        [TestCase(null, "1", "The blogger was not selected. You must do that before the post can be saved.")]
        [TestCase("1", "-1", "Could not find one of the tags. Did another user delete it?")]
        public async Task Check20CreateErrorsAsync(string blogId, string tagId, string expectedError)
        {
            using (var db = new SampleWebAppDb(TestDb.Options))
            {
                //SETUP
                var snap = new DbSnapShot(db);
                var service = new DetailPostServiceAsync(db);
                var dto = await service.GetCreateDtoAsync();
                dto.Title = "New post";
                dto.Content = "Some content";
                dto.Bloggers.SelectedValue = blogId == "1" ? db.Blogs.First().BlogId.ToString() : blogId;
                dto.UserChosenTags.FinalSelection = new[] { tagId == "1" ? db.Tags.First().TagId.ToString() : tagId };

                //ATTEMPT
                var status = await service.CreateAsync(dto);

                //VERIFY
                status.IsValid.ShouldEqual(false);
                status.Errors.Count.ShouldEqual(1);
                status.Errors[0].ErrorResult.ErrorMessage.ShouldEqual(expectedError);
                snap.CheckSnapShot(db);
            }
        }

        [Test]
        public async Task Check21UpdateErrorAsync()
        {
            using (var db = new SampleWebAppDb(TestDb.Options))
            {
                //SETUP
                var service = new DetailPostServiceAsync(db);
                var postId = db.Posts.AsNoTracking().OrderBy(x => x.PostId).First().PostId;
                var dto = await service.GetDetailAsync(postId);
                dto.Bloggers.SelectedValue = "-1";
                dto.UserChosenTags.FinalSelection = new[] { db.Tags.First().TagId.ToString() };

                //ATTEMPT
                var status = await service.UpdateAsync(dto);

                //VERIFY
                status.IsValid.ShouldEqual(false);
                status.Errors.Count.ShouldEqual(1);
                status.Errors[0].ErrorResult.ErrorMessage.ShouldEqual("Could not find the blogger you selected. Did another user delete it?");
            }
        }
    }
}
