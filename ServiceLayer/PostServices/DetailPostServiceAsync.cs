#region licence
// The MIT License (MIT)
// 
// Filename: DetailPostServiceAsync.cs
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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DataLayer.DataClasses;
using DataLayer.DataClasses.Concrete;
using Microsoft.EntityFrameworkCore;
using StatusGeneric;

namespace ServiceLayer.PostServices
{
    public class DetailPostServiceAsync : IDetailPostServiceAsync
    {
        private readonly SampleWebAppDb _db;

        public DetailPostServiceAsync(SampleWebAppDb db)
        {
            _db = db;
        }

        public async Task<DetailPostDtoAsync> GetNewAsync()
        {
            var dto = new DetailPostDtoAsync();
            await SetupSecondaryDataAsync(dto, new int[0]);
            return dto;
        }

        public async Task<DetailPostDtoAsync> GetForEditAsync(int postId)
        {
            var dto = await _db.Posts.AsNoTracking()
                .Where(x => x.PostId == postId)
                .Select(x => new DetailPostDtoAsync
                {
                    PostId = x.PostId,
                    Title = x.Title,
                    Content = x.Content,
                    BloggerName = x.Blogger.Name,
                    LastUpdated = x.LastUpdated,
                    BlogId = x.BlogId,
                    Tags = x.Tags.ToList()
                })
                .SingleOrDefaultAsync();
            if (dto == null)
                return null;

            await SetupSecondaryDataAsync(dto, dto.Tags.Select(x => x.TagId));
            dto.Bloggers.SetSelectedValue(dto.BlogId.ToString("D"));
            return dto;
        }

        public async Task<DetailPostDtoAsync> ResetDtoAsync(DetailPostDtoAsync dto)
        {
            var selectedBlogger = dto.Bloggers?.SelectedValue;
            var selectedTags = dto.UserChosenTags?.FinalSelection;
            var selectedTagIds = (selectedTags ?? new string[0])
                .Select(x => int.TryParse(x, out var id) ? id : 0).ToList();
            dto.Bloggers = new UiClasses.DropDownListType();
            dto.UserChosenTags = new UiClasses.MultiSelectListType();
            await SetupSecondaryDataAsync(dto, selectedTagIds);
            dto.Bloggers.SelectedValue = selectedBlogger;
            dto.UserChosenTags.FinalSelection = selectedTags;
            return dto;
        }

        public async Task<IStatusGeneric> CreateAsync(DetailPostDtoAsync dto)
        {
            var status = new StatusGenericHandler();
            var tags = await CheckBloggerAndGetTagsAsync(dto, status);
            if (status.HasErrors)
                return status;

            var post = new Post
            {
                Title = dto.Title,
                Content = dto.Content,
                BlogId = dto.BlogId,
                Tags = tags
            };
            _db.Posts.Add(post);
            return await SaveAndSetMessageAsync(status, "Successfully created a Post");
        }

        public async Task<IStatusGeneric> UpdateAsync(DetailPostDtoAsync dto)
        {
            var status = new StatusGenericHandler();
            var post = await _db.Posts.Include(x => x.Tags).SingleOrDefaultAsync(x => x.PostId == dto.PostId);
            if (post == null)
                return status.AddError("Could not find the post you were editing. Did another user delete it?");

            var tags = await CheckBloggerAndGetTagsAsync(dto, status);
            if (status.HasErrors)
                return status;

            post.Title = dto.Title;
            post.Content = dto.Content;
            post.BlogId = dto.BlogId;
            post.Tags.Clear();
            foreach (var tag in tags)
                post.Tags.Add(tag);
            _db.Entry(post).Property(x => x.LastUpdated).IsModified = true;
            return await SaveAndSetMessageAsync(status, "Successfully updated the Post");
        }

        //---------------------------------------------------
        //private helpers

        private async Task SetupSecondaryDataAsync(DetailPostDtoAsync dto, IEnumerable<int> preselectedTagIds)
        {
            var bloggers = await _db.Blogs.AsNoTracking().ToListAsync();
            var allTags = await _db.Tags.AsNoTracking().ToListAsync();
            dto.Bloggers.SetupDropDownListContent(
                bloggers
                    .Select(x => new KeyValuePair<string, string>(x.Name, x.BlogId.ToString("D"))),
                "--- choose blogger ---");
            var allTagOptions = allTags.Select(x => new KeyValuePair<string, int>(x.Name, x.TagId)).ToList();
            dto.UserChosenTags.SetupMultiSelectList(
                allTagOptions,
                allTagOptions.Where(x => preselectedTagIds.Contains(x.Value)));
        }

        private async Task<List<Tag>> CheckBloggerAndGetTagsAsync(DetailPostDtoAsync dto, StatusGenericHandler status)
        {
            var blogId = dto.Bloggers?.SelectedValueAsInt;
            if (blogId == null)
                status.AddError("The blogger was not selected. You must do that before the post can be saved.", nameof(DetailPostDtoAsync.Bloggers));
            else if (await _db.Blogs.FindAsync((int)blogId) == null)
                status.AddError("Could not find the blogger you selected. Did another user delete it?", nameof(DetailPostDtoAsync.Bloggers));
            else
                dto.BlogId = (int)blogId;

            var requiredTagIds = dto.UserChosenTags?.GetFinalSelectionAsInts() ?? new int[0];
            if (!requiredTagIds.Any())
            {
                status.AddError("You must select at least one tag for the post.", nameof(DetailPostDtoAsync.UserChosenTags));
                return null;
            }

            var tags = await _db.Tags.Where(x => requiredTagIds.Contains(x.TagId)).ToListAsync();
            if (tags.Count != requiredTagIds.Distinct().Count())
            {
                status.AddError("Could not find one of the tags. Did another user delete it?", nameof(DetailPostDtoAsync.UserChosenTags));
                return null;
            }
            return tags;
        }

        private async Task<IStatusGeneric> SaveAndSetMessageAsync(StatusGenericHandler status, string successMessage)
        {
            status.CombineStatuses(await _db.SaveChangesWithCheckingAsync());
            if (status.HasErrors)
                _db.ChangeTracker.Clear();
            else
                status.Message = successMessage;
            return status;
        }
    }
}
