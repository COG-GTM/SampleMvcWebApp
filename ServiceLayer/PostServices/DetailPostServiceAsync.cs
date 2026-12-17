#region licence
// The MIT License (MIT)
// 
// Filename: DetailPostServiceAsync.cs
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
                .Include(p => p.Blogger)
                .Include(p => p.Tags)
                .SingleOrDefaultAsync(p => p.PostId == postId);
            if (post == null)
                return null;

            var dto = DetailPostSetup.CopyPostToDto(post, new DetailPostDtoAsync());
            DetailPostSetup.SetupSecondaryData(dto, await _db.Blogs.AsNoTracking().ToListAsync(),
                await _db.Tags.AsNoTracking().ToListAsync(), dto.Tags.Select(x => x.TagId));
            return dto;
        }

        public async Task<DetailPostDtoAsync> GetCreateDtoAsync()
        {
            var dto = new DetailPostDtoAsync();
            DetailPostSetup.SetupSecondaryData(dto, await _db.Blogs.AsNoTracking().ToListAsync(),
                await _db.Tags.AsNoTracking().ToListAsync(), []);
            return dto;
        }

        public async Task<IStatusGeneric> CreateAsync(DetailPostDtoAsync dto)
        {
            var status = new StatusGenericHandler();
            var tags = await CheckBloggerAndTagsAsync(dto, status);
            if (status.HasErrors)
                return status;

            _db.Posts.Add(new Post { Title = dto.Title, Content = dto.Content, BlogId = dto.BlogId, Tags = tags });
            return await SaveAndSetMessageAsync(status, "Successfully created a Post");
        }

        public async Task<IStatusGeneric> UpdateAsync(DetailPostDtoAsync dto)
        {
            var status = new StatusGenericHandler();
            var post = await _db.Posts.Include(p => p.Tags).SingleOrDefaultAsync(p => p.PostId == dto.PostId);
            if (post == null)
                return status.AddError("Could not find the post you asked for. Did another user delete it?");

            var tags = await CheckBloggerAndTagsAsync(dto, status);
            if (status.HasErrors)
                return status;

            post.Title = dto.Title;
            post.Content = dto.Content;
            post.BlogId = dto.BlogId;
            post.Tags.Clear();
            tags.ForEach(post.Tags.Add);
            return await SaveAndSetMessageAsync(status, "Successfully updated the Post");
        }

        public async Task<DetailPostDtoAsync> ResetDtoAsync(DetailPostDtoAsync dto)
        {
            DetailPostSetup.ResetDto(dto, await _db.Blogs.AsNoTracking().ToListAsync(), await _db.Tags.AsNoTracking().ToListAsync());
            return dto;
        }

        //---------------------------------------------------
        //private helpers

        private async Task<List<Tag>> CheckBloggerAndTagsAsync(DetailPostDtoAsync dto, StatusGenericHandler status)
        {
            var blogId = dto.Bloggers.SelectedValueAsInt;
            if (blogId == null)
                status.AddError(DetailPostSetup.BloggerNotSelected, nameof(DetailPostDto.Bloggers));
            else if (await _db.Blogs.FindAsync((int)blogId) == null)
                status.AddError(DetailPostSetup.BloggerNotFound, nameof(DetailPostDto.Bloggers));
            else
                dto.BlogId = (int)blogId;

            var requiredTagIds = dto.UserChosenTags.GetFinalSelectionAsInts();
            var tags = await _db.Tags.Where(x => requiredTagIds.Contains(x.TagId)).ToListAsync();
            var tagError = DetailPostSetup.CheckTags(requiredTagIds, tags);
            if (tagError != null)
                status.AddError(tagError, nameof(DetailPostDto.UserChosenTags));
            else
                dto.Tags = tags;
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
