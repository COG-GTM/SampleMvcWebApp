#region licence
// The MIT License (MIT)
// 
// Filename: DetailPostService.cs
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

        public DetailPostDto GetDetail(int postId)
        {
            var post = _db.Posts.AsNoTracking()
                .Include(p => p.Blogger)
                .Include(p => p.Tags)
                .SingleOrDefault(p => p.PostId == postId);
            if (post == null)
                return null;

            var dto = DetailPostSetup.CopyPostToDto(post, new DetailPostDto());
            DetailPostSetup.SetupSecondaryData(dto, _db.Blogs.AsNoTracking().ToList(), _db.Tags.AsNoTracking().ToList(),
                dto.Tags.Select(x => x.TagId));
            return dto;
        }

        public DetailPostDto GetCreateDto()
        {
            var dto = new DetailPostDto();
            DetailPostSetup.SetupSecondaryData(dto, _db.Blogs.AsNoTracking().ToList(), _db.Tags.AsNoTracking().ToList(), []);
            return dto;
        }

        public IStatusGeneric Create(DetailPostDto dto)
        {
            var status = new StatusGenericHandler();
            var tags = CheckBloggerAndTags(dto, status);
            if (status.HasErrors)
                return status;

            _db.Posts.Add(new Post { Title = dto.Title, Content = dto.Content, BlogId = dto.BlogId, Tags = tags });
            return SaveAndSetMessage(status, "Successfully created a Post");
        }

        public IStatusGeneric Update(DetailPostDto dto)
        {
            var status = new StatusGenericHandler();
            var post = _db.Posts.Include(p => p.Tags).SingleOrDefault(p => p.PostId == dto.PostId);
            if (post == null)
                return status.AddError("Could not find the post you asked for. Did another user delete it?");

            var tags = CheckBloggerAndTags(dto, status);
            if (status.HasErrors)
                return status;

            post.Title = dto.Title;
            post.Content = dto.Content;
            post.BlogId = dto.BlogId;
            post.Tags.Clear();
            tags.ForEach(post.Tags.Add);
            return SaveAndSetMessage(status, "Successfully updated the Post");
        }

        public DetailPostDto ResetDto(DetailPostDto dto)
        {
            DetailPostSetup.ResetDto(dto, _db.Blogs.AsNoTracking().ToList(), _db.Tags.AsNoTracking().ToList());
            return dto;
        }

        //---------------------------------------------------
        //private helpers

        private List<Tag> CheckBloggerAndTags(DetailPostDto dto, StatusGenericHandler status)
        {
            var blogId = dto.Bloggers.SelectedValueAsInt;
            if (blogId == null)
                status.AddError(DetailPostSetup.BloggerNotSelected, nameof(DetailPostDto.Bloggers));
            else if (_db.Blogs.Find((int)blogId) == null)
                status.AddError(DetailPostSetup.BloggerNotFound, nameof(DetailPostDto.Bloggers));
            else
                dto.BlogId = (int)blogId;

            var requiredTagIds = dto.UserChosenTags.GetFinalSelectionAsInts();
            var tags = _db.Tags.Where(x => requiredTagIds.Contains(x.TagId)).ToList();
            var tagError = DetailPostSetup.CheckTags(requiredTagIds, tags);
            if (tagError != null)
                status.AddError(tagError, nameof(DetailPostDto.UserChosenTags));
            else
                dto.Tags = tags;
            return tags;
        }

        private IStatusGeneric SaveAndSetMessage(StatusGenericHandler status, string successMessage)
        {
            status.CombineStatuses(_db.SaveChangesWithChecking());
            if (status.HasErrors)
                _db.ChangeTracker.Clear();
            else
                status.Message = successMessage;
            return status;
        }
    }
}
