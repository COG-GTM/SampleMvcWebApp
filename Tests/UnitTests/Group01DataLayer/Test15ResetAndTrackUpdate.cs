#region licence
// The MIT License (MIT)
// 
// Filename: Test15ResetAndTrackUpdate.cs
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
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Tests.Helpers;

namespace Tests.UnitTests.Group01DataLayer
{
    class Test15ResetAndTrackUpdate
    {
        [OneTimeSetUp]
        public void FixtureSetUp()
        {
            using (var db = TestDb.CreateContext())
                DataLayerInitialise.InitialiseThis(db, true);
        }

        [SetUp]
        public void SetUp()
        {
            using (var db = TestDb.CreateContext())
                DataLayerInitialise.ResetBlogs(db, TestDataSelection.Small);
        }

        [Test]
        public void Check01ResetBlogsSmallCounts()
        {
            using (var db = TestDb.CreateContext())
            {
                //VERIFY
                db.Blogs.Count().ShouldEqual(2);
                db.Posts.Count().ShouldEqual(3);
                db.Tags.Count().ShouldEqual(3);
            }
        }

        [Test]
        public void Check02ResetBlogsMediumCounts()
        {
            using (var db = TestDb.CreateContext())
            {
                //ATTEMPT
                DataLayerInitialise.ResetBlogs(db, TestDataSelection.Medium);

                //VERIFY
                db.Blogs.Count().ShouldEqual(4);
                db.Posts.Count().ShouldEqual(17);
                db.Tags.Count().ShouldEqual(8);
                db.Posts.All(x => x.Tags.Any()).ShouldEqual(true);
            }
        }

        [Test]
        public void Check03ResetBlogsMediumTwiceGivesSameCounts()
        {
            using (var db = TestDb.CreateContext())
            {
                //ATTEMPT
                DataLayerInitialise.ResetBlogs(db, TestDataSelection.Medium);
                DataLayerInitialise.ResetBlogs(db, TestDataSelection.Medium);

                //VERIFY
                db.Blogs.Count().ShouldEqual(4);
                db.Posts.Count().ShouldEqual(17);
                db.Tags.Count().ShouldEqual(8);
            }
        }

        [Test]
        public void Check04InitialiseThisKeepsTagsWhenNoBlogs()
        {
            using (var db = TestDb.CreateContext())
            {
                //SETUP
                db.Posts.RemoveRange(db.Posts);
                db.Blogs.RemoveRange(db.Blogs);
                db.SaveChanges();

                //ATTEMPT
                DataLayerInitialise.InitialiseThis(db, false);

                //VERIFY
                db.Blogs.Count().ShouldEqual(0);
                db.Tags.Count().ShouldEqual(3);
            }
        }

        [Test]
        public void Check10LastUpdatedSetOnAdd()
        {
            using (var db = TestDb.CreateContext())
            {
                //SETUP
                var before = DateTime.UtcNow.AddSeconds(-1);
                var post = new Post
                {
                    Title = "New post",
                    Content = "Some content",
                    Blogger = db.Blogs.OrderBy(x => x.BlogId).First(),
                    Tags = db.Tags.OrderBy(x => x.TagId).Take(1).ToList()
                };

                //ATTEMPT
                db.Posts.Add(post);
                db.SaveChanges();

                //VERIFY
                var loaded = db.Posts.AsNoTracking().Single(x => x.PostId == post.PostId);
                ClassicAssert.GreaterOrEqual(loaded.LastUpdated, before);
                ClassicAssert.LessOrEqual(loaded.LastUpdated, DateTime.UtcNow.AddSeconds(1));
            }
        }

        [Test]
        public void Check11LastUpdatedSetOnUpdate()
        {
            DateTime originalLastUpdated;
            int postId;
            using (var db = TestDb.CreateContext())
            {
                var post = db.Posts.AsNoTracking().OrderBy(x => x.PostId).First();
                originalLastUpdated = post.LastUpdated;
                postId = post.PostId;
            }

            using (var db = TestDb.CreateContext())
            {
                //ATTEMPT
                var post = db.Posts.Single(x => x.PostId == postId);
                post.Title = Guid.NewGuid().ToString("N");
                db.SaveChanges();
            }

            //VERIFY
            using (var db = TestDb.CreateContext())
                ClassicAssert.Greater(db.Posts.Single(x => x.PostId == postId).LastUpdated, originalLastUpdated);
        }

        [Test]
        public async Task Check12LastUpdatedSetOnSaveChangesAsync()
        {
            DateTime originalLastUpdated;
            int postId;
            using (var db = TestDb.CreateContext())
            {
                var post = await db.Posts.AsNoTracking().OrderBy(x => x.PostId).FirstAsync();
                originalLastUpdated = post.LastUpdated;
                postId = post.PostId;
            }

            using (var db = TestDb.CreateContext())
            {
                //ATTEMPT
                var post = await db.Posts.SingleAsync(x => x.PostId == postId);
                post.Content = Guid.NewGuid().ToString("N");
                await db.SaveChangesAsync();
            }

            //VERIFY
            using (var db = TestDb.CreateContext())
                ClassicAssert.Greater((await db.Posts.SingleAsync(x => x.PostId == postId)).LastUpdated, originalLastUpdated);
        }

        [Test]
        public void Check14LastUpdatedSetWhenSavedWithOtherEntities()
        {
            DateTime originalLastUpdated;
            int postId;
            using (var db = TestDb.CreateContext())
            {
                var post = db.Posts.AsNoTracking().OrderBy(x => x.PostId).First();
                originalLastUpdated = post.LastUpdated;
                postId = post.PostId;
            }

            using (var db = TestDb.CreateContext())
            {
                //ATTEMPT
                db.Blogs.OrderBy(x => x.BlogId).First().Name = Guid.NewGuid().ToString("N").Substring(0, 10);
                db.Tags.Add(new Tag { Name = "Mixed", Slug = "mixed" });
                db.Posts.Single(x => x.PostId == postId).Title = Guid.NewGuid().ToString("N");
                db.SaveChanges();
            }

            //VERIFY
            using (var db = TestDb.CreateContext())
                ClassicAssert.Greater(db.Posts.Single(x => x.PostId == postId).LastUpdated, originalLastUpdated);
        }

        [Test]
        public void Check13LastUpdatedSetBySaveChangesWithChecking()
        {
            using (var db = TestDb.CreateContext())
            {
                //SETUP
                var post = db.Posts.OrderBy(x => x.PostId).First();
                var originalLastUpdated = post.LastUpdated;

                //ATTEMPT
                post.Title = Guid.NewGuid().ToString("N");
                var status = db.SaveChangesWithChecking();

                //VERIFY
                status.IsValid.ShouldEqual(true, status.Errors.Select(x => x.ErrorResult));
                ClassicAssert.Greater(db.Posts.AsNoTracking().Single(x => x.PostId == post.PostId).LastUpdated, originalLastUpdated);
            }
        }
    }
}
