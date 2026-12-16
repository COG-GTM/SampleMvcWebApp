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
using System.Linq;
using System.Threading.Tasks;
using DataLayer.DataClasses;
using DataLayer.Startup;
using DataLayer.Startup.Internal;
using GenericServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ServiceLayer.PostServices;
using Tests.Helpers;

namespace Tests.UnitTests.Group03ServiceLayer
{
    class Test20DetailPostServices
    {
        private ServiceProvider _services;

        [OneTimeSetUp]
        public void SetUpFixture()
        {
            _services = TestDb.ServiceLayerServices().BuildServiceProvider();
        }

        [OneTimeTearDown]
        public void TearDownFixture()
        {
            _services.Dispose();
        }

        [SetUp]
        public void SetUp()
        {
            using (var db = TestDb.Create())
                DataLayerInitialise.ResetBlogs(db, TestDataSelection.Small);
        }

        [Test]
        public void Check01UpdatePostAndSaveReplacesBloggerAndTags()
        {
            int postId, newBlogId, oldTagCount;
            int[] newTagIds;
            DbSnapShot snap;
            using (var db = TestDb.Create())
            {
                var post = db.Posts.Include(x => x.Tags).First();
                postId = post.PostId;
                newBlogId = db.Blogs.First(x => x.BlogId != post.BlogId).BlogId;
                var currentTagIds = post.Tags.Select(x => x.TagId).ToList();
                oldTagCount = currentTagIds.Count;
                newTagIds = db.Tags.Where(x => !currentTagIds.Contains(x.TagId)).Select(x => x.TagId).ToArray();
                snap = new DbSnapShot(db);
            }

            using (var scope = _services.CreateScope())
            {
                //SETUP
                var service = scope.ServiceProvider.GetRequiredService<ICrudServices>();
                var dto = service.UpdateSetup<DetailPostDto>(postId);
                dto.Title = "Updated via DetailPostServices";
                dto.Bloggers.SelectedValue = newBlogId.ToString();
                dto.UserChosenTags.FinalSelection = newTagIds.Select(x => x.ToString()).ToArray();

                //ATTEMPT
                var status = service.UpdatePostAndSave(dto);

                //VERIFY
                status.IsValid.ShouldEqual(true, status.GetAllErrors());
            }
            CheckPostUpdated(postId, newBlogId, newTagIds, newTagIds.Length - oldTagCount, snap);
        }

        [Test]
        public async Task Check02UpdatePostAndSaveAsyncReplacesBloggerAndTags()
        {
            int postId, newBlogId, oldTagCount;
            int[] newTagIds;
            DbSnapShot snap;
            using (var db = TestDb.Create())
            {
                var post = db.Posts.Include(x => x.Tags).First();
                postId = post.PostId;
                newBlogId = db.Blogs.First(x => x.BlogId != post.BlogId).BlogId;
                var currentTagIds = post.Tags.Select(x => x.TagId).ToList();
                oldTagCount = currentTagIds.Count;
                newTagIds = db.Tags.Where(x => !currentTagIds.Contains(x.TagId)).Select(x => x.TagId).ToArray();
                snap = new DbSnapShot(db);
            }

            using (var scope = _services.CreateScope())
            {
                //SETUP
                var service = scope.ServiceProvider.GetRequiredService<ICrudServicesAsync>();
                var dto = await service.UpdateSetupAsync<DetailPostDtoAsync>(postId);
                dto.Title = "Updated via DetailPostServices";
                dto.Bloggers.SelectedValue = newBlogId.ToString();
                dto.UserChosenTags.FinalSelection = newTagIds.Select(x => x.ToString()).ToArray();

                //ATTEMPT
                var status = await service.UpdatePostAndSaveAsync(dto);

                //VERIFY
                status.IsValid.ShouldEqual(true, status.GetAllErrors());
            }
            CheckPostUpdated(postId, newBlogId, newTagIds, newTagIds.Length - oldTagCount, snap);
        }

        private static void CheckPostUpdated(int postId, int newBlogId, int[] newTagIds, int postTagLinkChange, DbSnapShot snap)
        {
            using (var db = TestDb.Create())
            {
                var post = db.Posts.Include(x => x.Tags).Single(x => x.PostId == postId);
                post.Title.ShouldEqual("Updated via DetailPostServices");
                post.BlogId.ShouldEqual(newBlogId);
                CollectionAssert.AreEquivalent(newTagIds, post.Tags.Select(x => x.TagId));
                snap.CheckSnapShot(db, postTagLinkChange: postTagLinkChange);
            }
        }
    }
}
