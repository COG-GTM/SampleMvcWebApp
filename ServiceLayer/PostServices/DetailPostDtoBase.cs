#region licence
// The MIT License (MIT)
// 
// Filename: DetailPostDtoBase.cs
// Date Created: 2014/08/16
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
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using DataLayer.DataClasses;
using DataLayer.DataClasses.Concrete;
using Microsoft.EntityFrameworkCore;
using ServiceLayer.UiClasses;
using StatusGeneric;

namespace ServiceLayer.PostServices
{
    /// <summary>
    /// This holds the properties and the secondary data setup used by both <see cref="DetailPostDto"/> and <see cref="DetailPostDtoAsync"/>.
    /// The setup/save methods are called via the extension methods in <see cref="DetailPostServices"/>.
    /// </summary>
    public abstract class DetailPostDtoBase
    {
        [UIHint("HiddenInput")]
        [Key]
        public int PostId { get; set; }

        [MinLength(2), MaxLength(128)]
        public string Title { get; set; }

        [DataType(DataType.MultilineText)]
        [Required]
        public string Content { get; set; }

        //AutoMapper understands that this means Blogger.Name and fills it with the Name of the Blogger
        [ReadOnly(true)]
        public string BloggerName { get; set; }

        //-------------------------------------------
        //properties that cannot be set directly (The data layer looks after them)

        [ScaffoldColumn(false)]
        [ReadOnly(true)]
        public DateTime LastUpdated { get; set; }

        //------------------------------------------
        //these two items are altered by the SetupRestOfDto method based on the user's selection

        [UIHint("HiddenInput")]
        public int BlogId { get; set; }

        [ScaffoldColumn(false)]
        public ICollection<Tag> Tags { get; set; }

        //-------------------------------------------
        //now the various lists for user interaction

        /// <summary>
        /// This allows a single blogger to be chosen from the list
        /// </summary>
        public DropDownListType Bloggers { get; set; }

        public MultiSelectListType UserChosenTags { get; set; }

        //-------------------------------------------
        //calculated properties to help display

        /// <summary>
        /// When it was last updated in DateTime format
        /// </summary>
        public DateTime LastUpdatedUtc { get { return DateTime.SpecifyKind(LastUpdated, DateTimeKind.Utc); } }

        public string TagNames { get { return string.Join(", ", (Tags ?? Enumerable.Empty<Tag>()).Select(x => x.Name)); } }

        protected DetailPostDtoBase()
        {
            Bloggers = new DropDownListType();
            UserChosenTags = new MultiSelectListType();
        }

        //----------------------------------------------
        //secondary data setup

        /// <summary>
        /// This sets up the dropdownlist for the possible bloggers and the MultiSelectList of tags
        /// </summary>
        internal void SetupSecondaryData(SampleWebAppDb db)
        {
            SetupLists(db.Blogs.ToList(), db.Tags.ToList());
        }

        internal async Task SetupSecondaryDataAsync(SampleWebAppDb db)
        {
            SetupLists(await db.Blogs.ToListAsync(), await db.Tags.ToListAsync());
        }

        /// <summary>
        /// This checks the user's blogger/tags selection and sets the BlogId and Tags, which are then copied to the Post entity
        /// </summary>
        internal IStatusGeneric SetupRestOfDto(SampleWebAppDb db)
        {
            var status = new StatusGenericHandler();
            var blogId = Bloggers.SelectedValueAsInt;
            var requiredTagIds = UserChosenTags.GetFinalSelectionAsInts();

            var errMsg = CheckBlogger(blogId, blogId != null && db.Blogs.Find((int)blogId) != null);
            if (errMsg != null)
                status.AddError(errMsg, nameof(Bloggers));

            errMsg = CheckTags(requiredTagIds, requiredTagIds.Count(x => db.Tags.Find(x) != null));
            if (errMsg != null)
                status.AddError(errMsg, nameof(UserChosenTags));

            if (status.IsValid)
            {
                if (PostId != 0)
                    //This is an update so we need to load the post's current tags so that they are replaced
                    db.Posts.Include(p => p.Tags).SingleOrDefault(p => p.PostId == PostId);
                BlogId = (int)blogId;
                //Find returns the tags already tracked by the check above, and avoids Contains, which EF Core 8 turns into OPENJSON (needs compatibility level 130+)
                Tags = requiredTagIds.Select(x => db.Tags.Find(x)).ToList();
            }
            return status;
        }

        internal async Task<IStatusGeneric> SetupRestOfDtoAsync(SampleWebAppDb db)
        {
            var status = new StatusGenericHandler();
            var blogId = Bloggers.SelectedValueAsInt;
            var requiredTagIds = UserChosenTags.GetFinalSelectionAsInts();

            var errMsg = CheckBlogger(blogId, blogId != null && await db.Blogs.FindAsync((int)blogId) != null);
            if (errMsg != null)
                status.AddError(errMsg, nameof(Bloggers));

            var numTagsFound = 0;
            foreach (var tagId in requiredTagIds)
                if (await db.Tags.FindAsync(tagId) != null)
                    numTagsFound++;
            errMsg = CheckTags(requiredTagIds, numTagsFound);
            if (errMsg != null)
                status.AddError(errMsg, nameof(UserChosenTags));

            if (status.IsValid)
            {
                if (PostId != 0)
                    //This is an update so we need to load the post's current tags so that they are replaced
                    await db.Posts.Include(p => p.Tags).SingleOrDefaultAsync(p => p.PostId == PostId);
                BlogId = (int)blogId;
                //Find returns the tags already tracked by the check above, and avoids Contains, which EF Core 8 turns into OPENJSON (needs compatibility level 130+)
                Tags = new List<Tag>();
                foreach (var tagId in requiredTagIds)
                    Tags.Add(await db.Tags.FindAsync(tagId));
            }
            return status;
        }

        //---------------------------------------------------
        //private helpers

        private void SetupLists(List<Blog> blogs, List<Tag> tags)
        {
            Bloggers.SetupDropDownListContent(
                blogs.Select(x => new KeyValuePair<string, string>(x.Name, x.BlogId.ToString("D"))),
                "--- choose blogger ---");
            if (PostId != 0 && Bloggers.SelectedValue == null)
                //there is an entry, so set the selected value to that
                Bloggers.SetSelectedValue(BlogId.ToString("D"));

            //On a redisplay after an error the Tags may not be set, in which case we keep the user's selection
            var selectedTagIds = Tags?.Select(x => x.TagId).ToArray() ?? UserChosenTags.GetFinalSelectionAsInts();
            UserChosenTags.SetupMultiSelectList(
                tags.Select(x => new KeyValuePair<string, int>(x.Name, x.TagId)),
                tags.Where(x => selectedTagIds.Contains(x.TagId)).Select(x => new KeyValuePair<string, int>(x.Name, x.TagId)));
        }

        private static string CheckBlogger(int? blogId, bool bloggerFound)
        {
            if (blogId == null)
                return "The blogger was not selected. You must do that before the post can be saved.";
            return bloggerFound ? null : "Could not find the blogger you selected. Did another user delete it?";
        }

        private static string CheckTags(int[] requiredTagIds, int numTagsFound)
        {
            if (!requiredTagIds.Any())
                return "You must select at least one tag for the post.";
            return numTagsFound == requiredTagIds.Length ? null : "Could not find one of the tags. Did another user delete it?";
        }
    }
}
