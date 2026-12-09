#region licence
// The MIT License (MIT)
// 
// Filename: DetailPostService.cs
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
using DataLayer.DataClasses;
using DataLayer.DataClasses.Concrete;
using Microsoft.EntityFrameworkCore;
using StatusGeneric;

namespace ServiceLayer.PostServices
{
    public class DetailPostService : IDetailPostService
    {
        private readonly SampleWebAppDb _db;

        public DetailPostService(SampleWebAppDb db)
        {
            _db = db;
        }

        public DetailPostDto GetNew()
        {
            return SetupSecondaryData(new DetailPostDto { Tags = new List<Tag>() }, []);
        }

        public DetailPostDto GetForEdit(int postId)
        {
            var post = _db.Posts.AsNoTracking()
                .Include(p => p.Blogger)
                .Include(p => p.Tags)
                .SingleOrDefault(p => p.PostId == postId);
            if (post == null)
                return null;

            var dto = new DetailPostDto
            {
                PostId = post.PostId,
                Title = post.Title,
                Content = post.Content,
                BloggerName = post.Blogger.Name,
                LastUpdated = post.LastUpdated,
                BlogId = post.BlogId,
                Tags = post.Tags
            };
            return SetupSecondaryData(dto, post.Tags.Select(x => x.TagId));
        }

        public DetailPostDto ResetDto(DetailPostDto dto)
        {
            dto.Bloggers ??= new();
            dto.UserChosenTags ??= new();
            return SetupSecondaryData(dto, dto.UserChosenTags.GetFinalSelectionAsInts());
        }

        public IStatusGeneric Create(DetailPostDto dto)
        {
            var status = new StatusGenericHandler();
            var tags = SetupRestOfDto(dto, status);
            if (!status.IsValid)
                return status;

            var post = new Post { Title = dto.Title, Content = dto.Content, BlogId = dto.BlogId, Tags = tags };
            _db.Posts.Add(post);
            return ValidateAndSave(post, status, DetailPostServiceShared.CreateSuccessMessage);
        }

        public IStatusGeneric Update(DetailPostDto dto)
        {
            var status = new StatusGenericHandler();
            var post = _db.Posts.Include(p => p.Tags).SingleOrDefault(p => p.PostId == dto.PostId);
            if (post == null)
            {
                status.AddError(DetailPostServiceShared.PostNotFoundMessage);
                return status;
            }

            var tags = SetupRestOfDto(dto, status);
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
            return ValidateAndSave(post, status, DetailPostServiceShared.UpdateSuccessMessage);
        }

        //---------------------------------------------------
        //private helpers

        private DetailPostDto SetupSecondaryData(DetailPostDto dto, IEnumerable<int> selectedTagIds)
        {
            DetailPostServiceShared.SetupSecondaryData(dto.Bloggers, dto.UserChosenTags, dto.PostId, dto.BlogId,
                _db.Blogs.AsNoTracking().ToList(), _db.Tags.AsNoTracking().ToList(), selectedTagIds);
            return dto;
        }

        private List<Tag> SetupRestOfDto(DetailPostDto dto, StatusGenericHandler status)
        {
            var blogId = dto.Bloggers?.SelectedValueAsInt;
            if (blogId == null)
                status.AddError(DetailPostServiceShared.BloggerNotSelectedMessage, nameof(DetailPostDto.Bloggers));
            else if (_db.Blogs.Find((int)blogId) == null)
                status.AddError(DetailPostServiceShared.BloggerNotFoundMessage, nameof(DetailPostDto.Bloggers));
            else
                dto.BlogId = (int)blogId;

            var requiredTagIds = dto.UserChosenTags?.GetFinalSelectionAsInts() ?? [];
            if (!requiredTagIds.Any())
            {
                status.AddError(DetailPostServiceShared.NoTagsSelectedMessage, nameof(DetailPostDto.UserChosenTags));
                return null;
            }

            var tags = _db.Tags.Where(x => requiredTagIds.Contains(x.TagId)).ToList();
            if (tags.Count != requiredTagIds.Distinct().Count())
                status.AddError(DetailPostServiceShared.TagNotFoundMessage, nameof(DetailPostDto.UserChosenTags));
            dto.Tags = tags;
            return tags;
        }

        private IStatusGeneric ValidateAndSave(Post post, StatusGenericHandler status, string successMessage)
        {
            status.CombineStatuses(DetailPostServiceShared.ValidatePost(post));
            if (status.IsValid)
            {
                try
                {
                    _db.SaveChanges();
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
