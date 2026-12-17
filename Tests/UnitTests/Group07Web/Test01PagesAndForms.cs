#region licence
// The MIT License (MIT)
// 
// Filename: Test01PagesAndForms.cs
// Date Created: 2026/12/17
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
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DataLayer.DataClasses;
using DataLayer.Startup;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Tests.Helpers;

namespace Tests.UnitTests.Group07Web
{
    [TestFixture]
    public class Test01PagesAndForms
    {
        private TestWebApplicationFactory _factory;
        private HttpClient _client;

        [OneTimeSetUp]
        public void FixtureSetUp()
        {
            _factory = new TestWebApplicationFactory();
            _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        }

        [OneTimeTearDown]
        public void FixtureTearDown()
        {
            _client.Dispose();
            _factory.Dispose();
        }

        [SetUp]
        public void SetUp()
        {
            using (var db = new SampleWebAppDb(TestDbHelper.Options))
            {
                DataLayerInitialise.ResetBlogs(db, TestDataSelection.Small);
            }
        }

        [TestCase("/")]
        [TestCase("/Home/About")]
        [TestCase("/Home/Contact")]
        [TestCase("/Home/Internals")]
        [TestCase("/Blogs")]
        [TestCase("/Blogs/Create")]
        [TestCase("/Tags")]
        [TestCase("/Tags/Create")]
        [TestCase("/TagsAsync")]
        [TestCase("/Posts")]
        [TestCase("/Posts/Create")]
        [TestCase("/PostsAsync")]
        [TestCase("/PostsAsync/Create")]
        public async Task Check01GetPageOk(string url)
        {
            //ATTEMPT
            var response = await _client.GetAsync(url);

            //VERIFY
            response.StatusCode.ShouldEqual(HttpStatusCode.OK);
        }

        [Test]
        public async Task Check02GetEditPagesOk()
        {
            //SETUP
            int blogId, tagId, postId;
            using (var db = new SampleWebAppDb(TestDbHelper.Options))
            {
                blogId = db.Blogs.Min(x => x.BlogId);
                tagId = db.Tags.Min(x => x.TagId);
                postId = db.Posts.Min(x => x.PostId);
            }

            //ATTEMPT & VERIFY
            foreach (var url in new[] { $"/Blogs/Edit/{blogId}", $"/Tags/Edit/{tagId}", $"/Tags/Details/{tagId}",
                         $"/Posts/Edit/{postId}", $"/Posts/Details/{postId}", $"/PostsAsync/Edit/{postId}" })
                (await _client.GetAsync(url)).StatusCode.ShouldEqual(HttpStatusCode.OK, url);
        }

        [Test]
        public async Task Check10CreateAndEditBlogOk()
        {
            //ATTEMPT
            var createResponse = await PostFormAsync("/Blogs/Create", "/Blogs/Create",
                ("Name", "Web blog"), ("EmailAddress", "web@example.com"));
            int blogId;
            using (var db = new SampleWebAppDb(TestDbHelper.Options))
                blogId = db.Blogs.Single(x => x.Name == "Web blog").BlogId;
            var editResponse = await PostFormAsync($"/Blogs/Edit/{blogId}", $"/Blogs/Edit/{blogId}",
                ("BlogId", blogId.ToString()), ("Name", "Web blog edited"), ("EmailAddress", "web@example.com"));

            //VERIFY
            createResponse.StatusCode.ShouldEqual(HttpStatusCode.Redirect);
            editResponse.StatusCode.ShouldEqual(HttpStatusCode.Redirect);
            using (var db = new SampleWebAppDb(TestDbHelper.Options))
                db.Blogs.Single(x => x.BlogId == blogId).Name.ShouldEqual("Web blog edited");
        }

        [TestCase("/Tags")]
        [TestCase("/TagsAsync")]
        public async Task Check20CreateAndEditTagOk(string controllerUrl)
        {
            //ATTEMPT
            var createResponse = await PostFormAsync($"{controllerUrl}/Create", $"{controllerUrl}/Create",
                ("Name", "Web tag"), ("Slug", "webtag"));
            int tagId;
            using (var db = new SampleWebAppDb(TestDbHelper.Options))
                tagId = db.Tags.Single(x => x.Slug == "webtag").TagId;
            var editResponse = await PostFormAsync($"{controllerUrl}/Edit/{tagId}", $"{controllerUrl}/Edit/{tagId}",
                ("TagId", tagId.ToString()), ("Name", "Web tag edited"), ("Slug", "webtag"));

            //VERIFY
            createResponse.StatusCode.ShouldEqual(HttpStatusCode.Redirect);
            editResponse.StatusCode.ShouldEqual(HttpStatusCode.Redirect);
            using (var db = new SampleWebAppDb(TestDbHelper.Options))
                db.Tags.Single(x => x.TagId == tagId).Name.ShouldEqual("Web tag edited");
        }

        [Test]
        public async Task Check21CreateTagDuplicateSlugShowsError()
        {
            //SETUP
            string existingSlug;
            using (var db = new SampleWebAppDb(TestDbHelper.Options))
                existingSlug = db.Tags.OrderBy(x => x.TagId).First().Slug;

            //ATTEMPT
            var response = await PostFormAsync("/Tags/Create", "/Tags/Create", ("Name", "Dup"), ("Slug", existingSlug));

            //VERIFY
            response.StatusCode.ShouldEqual(HttpStatusCode.OK);
            WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync())
                .ShouldContain("The Slug on tag 'Dup' must be unique and is already being used.");
        }

        [TestCase("/Posts")]
        [TestCase("/PostsAsync")]
        public async Task Check30CreateAndEditPostOk(string controllerUrl)
        {
            //SETUP
            int blogId, tagId, otherTagId;
            using (var db = new SampleWebAppDb(TestDbHelper.Options))
            {
                blogId = db.Blogs.Min(x => x.BlogId);
                tagId = db.Tags.Min(x => x.TagId);
                otherTagId = db.Tags.Max(x => x.TagId);
            }

            //ATTEMPT
            var createResponse = await PostFormAsync($"{controllerUrl}/Create", $"{controllerUrl}/Create",
                ("Title", "Web post"), ("Content", "Some content."), ("Bloggers.SelectedValue", blogId.ToString()),
                ("UserChosenTags.FinalSelection", tagId.ToString()), ("UserChosenTags.FinalSelection", otherTagId.ToString()));
            int postId;
            using (var db = new SampleWebAppDb(TestDbHelper.Options))
                postId = db.Posts.Single(x => x.Title == "Web post").PostId;
            var editResponse = await PostFormAsync($"{controllerUrl}/Edit/{postId}", $"{controllerUrl}/Edit/{postId}",
                ("PostId", postId.ToString()), ("Title", "Web post edited"), ("Content", "Edited content."),
                ("Bloggers.SelectedValue", blogId.ToString()), ("UserChosenTags.FinalSelection", otherTagId.ToString()));

            //VERIFY
            createResponse.StatusCode.ShouldEqual(HttpStatusCode.Redirect);
            editResponse.StatusCode.ShouldEqual(HttpStatusCode.Redirect);
            using (var db = new SampleWebAppDb(TestDbHelper.Options))
            {
                var post = db.Posts.Include(x => x.Tags).Single(x => x.PostId == postId);
                post.Title.ShouldEqual("Web post edited");
                post.Tags.Select(x => x.TagId).Single().ShouldEqual(otherTagId);
            }
        }

        [Test]
        public async Task Check31CreatePostBadTitleShowsError()
        {
            //SETUP
            int blogId, tagId;
            using (var db = new SampleWebAppDb(TestDbHelper.Options))
            {
                blogId = db.Blogs.Min(x => x.BlogId);
                tagId = db.Tags.Min(x => x.TagId);
            }

            //ATTEMPT
            var response = await PostFormAsync("/Posts/Create", "/Posts/Create",
                ("Title", "Web post!"), ("Content", "Some content."), ("Bloggers.SelectedValue", blogId.ToString()),
                ("UserChosenTags.FinalSelection", tagId.ToString()));

            //VERIFY
            response.StatusCode.ShouldEqual(HttpStatusCode.OK);
            WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync())
                .ShouldContain("Sorry, but you can't get too excited and include a ! in the title.");
        }

        [Test]
        public async Task Check32PostWithoutAntiforgeryTokenRejected()
        {
            //ATTEMPT
            var response = await _client.PostAsync("/Blogs/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Name"] = "No token", ["EmailAddress"] = "none@example.com"
            }));

            //VERIFY
            response.StatusCode.ShouldEqual(HttpStatusCode.BadRequest);
        }

        //-------------------------------------------------------
        //private helper

        private async Task<HttpResponseMessage> PostFormAsync(string formUrl, string postUrl, params (string Key, string Value)[] fields)
        {
            var formHtml = await _client.GetStringAsync(formUrl);
            var token = Regex.Match(formHtml, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
            var content = new FormUrlEncodedContent(fields.Select(x => new KeyValuePair<string, string>(x.Key, x.Value))
                .Append(new KeyValuePair<string, string>("__RequestVerificationToken", token)));
            return await _client.PostAsync(postUrl, content);
        }
    }
}
