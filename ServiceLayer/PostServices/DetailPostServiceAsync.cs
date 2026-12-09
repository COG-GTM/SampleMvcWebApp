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
using System.ComponentModel.DataAnnotations;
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

        public Task<DetailPostDtoAsync> GetNewAsync()
        {
            return SetupSecondaryDataAsync(new DetailPostDtoAsync { Tags = new List<Tag>() }, []);
        }

        public async Task<DetailPostDtoAsync> GetForEditAsync(int postId)
        {
            var post = await _db.Posts.AsNoTracking()
                .Include(p => p.Blogger)
                .Include(p => p.Tags)
                .SingleOrDefaultAsync(p => p.PostId == postId);
            if (post == null)
                return null;

            var dto = new DetailPostDtoAsync
            {
                PostId = post.PostId,
                Title = post.Title,
                Content = post.Content,
                BloggerName = post.Blogger.Name,
                LastUpdated = post.LastUpdated,
                BlogId = post.BlogId,
                Tags = post.Tags
            };
            return await SetupSecondaryDataAsync(dto, post.Tags.Select(x => x.TagId));
        }

        public Task<DetailPostDtoAsync> ResetDtoAsync(DetailPostDtoAsync dto)
        {
            dto.Bloggers ??= new();
            dto.UserChosenTags ??= new();
            return SetupSecondaryDataAsync(dto, dto.UserChosenTags.GetFinalSelectionAsInts());
        }

        public async Task<IStatusGeneric> CreateAsync(DetailPostDtoAsync dto)
        {
            var status = new StatusGenericHandler();
            var tags = await SetupRestOfDtoAsync(dto, status);
            if (!status.IsValid)
                return status;

            var post = new Post { Title = dto.Title, Content = dto.Content, BlogId = dto.BlogId, Tags = tags };
            _db.Posts.Add(post);
            return await ValidateAndSaveAsync(post, status, DetailPostServiceShared.CreateSuccessMessage);
        }

        public async Task<IStatusGeneric> UpdateAsync(DetailPostDtoAsync dto)
        {
            var status = new StatusGenericHandler();
            var post = await _db.Posts.Include(p => p.Tags).SingleOrDefaultAsync(p => p.PostId == dto.PostId);
            if (post == null)
            {
                status.AddError(DetailPostServiceShared.PostNotFoundMessage);
                return status;
            }

            var tags = await SetupRestOfDtoAsync(dto, status);
            if (!status.IsValid)
            {
                _db.ChangeTracker.Clear();
                return status;
            }

            post.Title = dto.Title;
            post.Content = dto.Content;
            post.BlogId = dto.BlogId;
            post.Tags.Clear();
            tags.ForEach(post.Tags.Add);
            _db.Entry(post).State = EntityState.Modified;
            return await ValidateAndSaveAsync(post, status, DetailPostServiceShared.UpdateSuccessMessage);
        }

        //---------------------------------------------------
        //private helpers

        private async Task<DetailPostDtoAsync> SetupSecondaryDataAsync(DetailPostDtoAsync dto, IEnumerable<int> selectedTagIds)
        {
            var bloggers = await _db.Blogs.AsNoTracking().ToListAsync();
            var tags = await _db.Tags.AsNoTracking().ToListAsync();
            DetailPostServiceShared.SetupSecondaryData(dto.Bloggers, dto.UserChosenTags, dto.PostId, dto.BlogId,
                bloggers, tags, selectedTagIds);
            return dto;
        }

        private async Task<List<Tag>> SetupRestOfDtoAsync(DetailPostDtoAsync dto, StatusGenericHandler status)
        {
            var blogId = dto.Bloggers?.SelectedValueAsInt;
            if (blogId == null)
                status.AddError(DetailPostServiceShared.BloggerNotSelectedMessage, nameof(DetailPostDtoAsync.Bloggers));
            else if (await _db.Blogs.FindAsync((int)blogId) == null)
                status.AddError(DetailPostServiceShared.BloggerNotFoundMessage, nameof(DetailPostDtoAsync.Bloggers));
            else
                dto.BlogId = (int)blogId;

            var requiredTagIds = dto.UserChosenTags?.GetFinalSelectionAsInts() ?? [];
            if (!requiredTagIds.Any())
            {
                status.AddError(DetailPostServiceShared.NoTagsSelectedMessage, nameof(DetailPostDtoAsync.UserChosenTags));
                return null;
            }

            var tags = await _db.Tags.Where(x => requiredTagIds.Contains(x.TagId)).ToListAsync();
            if (tags.Count != requiredTagIds.Distinct().Count())
                status.AddError(DetailPostServiceShared.TagNotFoundMessage, nameof(DetailPostDtoAsync.UserChosenTags));
            dto.Tags = tags;
            return tags;
        }

        private async Task<IStatusGeneric> ValidateAndSaveAsync(Post post, StatusGenericHandler status, string successMessage)
        {
            status.CombineStatuses(DetailPostServiceShared.ValidatePost(post));
            if (status.IsValid)
            {
                try
                {
                    await _db.SaveChangesAsync();
                }
                catch (ValidationException ex)
                {
                    status.AddValidationResult(ex.ValidationResult);
                }
            }

            if (!status.IsValid)
                _db.ChangeTracker.Clear();
            else
                status.Message = successMessage;
            return status;
        }
    }
}
