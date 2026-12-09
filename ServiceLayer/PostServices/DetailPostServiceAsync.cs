#region licence
// The MIT License (MIT)
// 
// Filename: DetailPostServiceAsync.cs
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

        public async Task<DetailPostDtoAsync> GetDetailAsync(int postId)
        {
            var post = await _db.Posts.AsNoTracking()
                .Include(x => x.Blogger).Include(x => x.Tags)
                .SingleOrDefaultAsync(x => x.PostId == postId);
            if (post == null) return null;

            var dto = new DetailPostDtoAsync();
            dto.CopyFromPost(post);
            dto.SetupSecondaryData(await _db.Blogs.AsNoTracking().ToListAsync(), await _db.Tags.AsNoTracking().ToListAsync(),
                dto.Tags.Select(x => x.TagId));
            return dto;
        }

        public async Task<DetailPostDtoAsync> GetCreateDtoAsync()
        {
            var dto = new DetailPostDtoAsync();
            dto.SetupSecondaryData(await _db.Blogs.AsNoTracking().ToListAsync(), await _db.Tags.AsNoTracking().ToListAsync(), []);
            return dto;
        }

        public async Task<IStatusGeneric> CreateAsync(DetailPostDtoAsync dto)
        {
            var status = new StatusGenericHandler();
            var tags = await SetupRestOfDtoAsync(dto, status);
            if (!status.IsValid)
            {
                await ResetDtoAsync(dto);
                return status;
            }

            var post = new Post();
            dto.CopyToPost(post, tags);
            _db.Posts.Add(post);
            status.CombineStatuses(await _db.SaveChangesWithCheckingAsync());
            if (!status.IsValid)
            {
                _db.ChangeTracker.Clear();
                await ResetDtoAsync(dto);
                return status;
            }
            dto.PostId = post.PostId;
            dto.LastUpdated = post.LastUpdated;
            status.Message = "Successfully created a Post";
            return status;
        }

        public async Task<IStatusGeneric> UpdateAsync(DetailPostDtoAsync dto)
        {
            var status = new StatusGenericHandler();
            var post = await _db.Posts.Include(x => x.Tags).SingleOrDefaultAsync(x => x.PostId == dto.PostId);
            if (post == null)
            {
                await ResetDtoAsync(dto);
                return status.AddError(DetailPostDtoSetup.PostNotFound);
            }

            var tags = await SetupRestOfDtoAsync(dto, status);
            if (status.IsValid)
            {
                dto.CopyToPost(post, tags);
                status.CombineStatuses(await _db.SaveChangesWithCheckingAsync());
            }
            if (!status.IsValid)
            {
                _db.ChangeTracker.Clear();
                await ResetDtoAsync(dto);
                return status;
            }
            dto.LastUpdated = post.LastUpdated;
            status.Message = "Successfully updated the Post";
            return status;
        }

        public async Task<DetailPostDtoAsync> ResetDtoAsync(DetailPostDtoAsync dto)
        {
            var selectedBlogger = dto.Bloggers?.SelectedValue;
            var selectedTagIds = dto.UserChosenTags?.GetFinalSelectionAsInts() ?? [];
            dto.SetupSecondaryData(await _db.Blogs.AsNoTracking().ToListAsync(), await _db.Tags.AsNoTracking().ToListAsync(), selectedTagIds);
            if (selectedBlogger != null && dto.Bloggers.KeyValueList.Any(x => x.Value == selectedBlogger))
                dto.Bloggers.SelectedValue = selectedBlogger;
            return dto;
        }

        //---------------------------------------------------
        //private helpers

        private async Task<List<Tag>> SetupRestOfDtoAsync(DetailPostDto dto, StatusGenericHandler status)
        {
            var blogId = dto.Bloggers?.SelectedValueAsInt;
            if (blogId == null)
                status.AddError("The blogger was not selected. You must do that before the post can be saved.", nameof(DetailPostDto.Bloggers));
            else if (await _db.Blogs.FindAsync((int)blogId) == null)
                status.AddError("Could not find the blogger you selected. Did another user delete it?", nameof(DetailPostDto.Bloggers));
            else
                dto.BlogId = (int)blogId;

            var requiredTagIds = dto.UserChosenTags?.GetFinalSelectionAsInts() ?? [];
            if (!requiredTagIds.Any())
            {
                status.AddError("You must select at least one tag for the post.", nameof(DetailPostDto.UserChosenTags));
                return null;
            }
            var newTagsForPost = await _db.Tags.Where(x => requiredTagIds.Contains(x.TagId)).ToListAsync();
            if (newTagsForPost.Count != requiredTagIds.Distinct().Count())
            {
                status.AddError("Could not find one of the tags. Did another user delete it?", nameof(DetailPostDto.UserChosenTags));
                return null;
            }
            dto.Tags = newTagsForPost;
            return newTagsForPost;
        }
    }
}
