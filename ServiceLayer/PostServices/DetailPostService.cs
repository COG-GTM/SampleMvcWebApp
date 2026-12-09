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
                .Include(x => x.Blogger).Include(x => x.Tags)
                .SingleOrDefault(x => x.PostId == postId);
            if (post == null) return null;

            var dto = new DetailPostDto();
            dto.CopyFromPost(post);
            dto.SetupSecondaryData(_db.Blogs.AsNoTracking().ToList(), _db.Tags.AsNoTracking().ToList(),
                dto.Tags.Select(x => x.TagId));
            return dto;
        }

        public DetailPostDto GetCreateDto()
        {
            var dto = new DetailPostDto();
            dto.SetupSecondaryData(_db.Blogs.AsNoTracking().ToList(), _db.Tags.AsNoTracking().ToList(), []);
            return dto;
        }

        public IStatusGeneric Create(DetailPostDto dto)
        {
            var status = new StatusGenericHandler();
            var tags = SetupRestOfDto(dto, status);
            if (!status.IsValid)
            {
                ResetDto(dto);
                return status;
            }

            var post = new Post();
            dto.CopyToPost(post, tags);
            _db.Posts.Add(post);
            status.CombineStatuses(_db.SaveChangesWithChecking());
            if (!status.IsValid)
            {
                _db.ChangeTracker.Clear();
                ResetDto(dto);
                return status;
            }
            dto.PostId = post.PostId;
            dto.LastUpdated = post.LastUpdated;
            status.Message = "Successfully created a Post";
            return status;
        }

        public IStatusGeneric Update(DetailPostDto dto)
        {
            var status = new StatusGenericHandler();
            var post = _db.Posts.Include(x => x.Tags).SingleOrDefault(x => x.PostId == dto.PostId);
            if (post == null)
            {
                ResetDto(dto);
                return status.AddError(DetailPostDtoSetup.PostNotFound);
            }

            var tags = SetupRestOfDto(dto, status);
            if (status.IsValid)
            {
                dto.CopyToPost(post, tags);
                status.CombineStatuses(_db.SaveChangesWithChecking());
            }
            if (!status.IsValid)
            {
                _db.ChangeTracker.Clear();
                ResetDto(dto);
                return status;
            }
            dto.LastUpdated = post.LastUpdated;
            status.Message = "Successfully updated the Post";
            return status;
        }

        public DetailPostDto ResetDto(DetailPostDto dto)
        {
            var selectedBlogger = dto.Bloggers?.SelectedValue;
            var selectedTagIds = dto.UserChosenTags?.GetFinalSelectionAsInts() ?? [];
            dto.SetupSecondaryData(_db.Blogs.AsNoTracking().ToList(), _db.Tags.AsNoTracking().ToList(), selectedTagIds);
            if (selectedBlogger != null && dto.Bloggers.KeyValueList.Any(x => x.Value == selectedBlogger))
                dto.Bloggers.SelectedValue = selectedBlogger;
            return dto;
        }

        //---------------------------------------------------
        //private helpers

        private List<Tag> SetupRestOfDto(DetailPostDto dto, StatusGenericHandler status)
        {
            var blogId = dto.Bloggers?.SelectedValueAsInt;
            if (blogId == null)
                status.AddError("The blogger was not selected. You must do that before the post can be saved.", nameof(DetailPostDto.Bloggers));
            else if (_db.Blogs.Find((int)blogId) == null)
                status.AddError("Could not find the blogger you selected. Did another user delete it?", nameof(DetailPostDto.Bloggers));
            else
                dto.BlogId = (int)blogId;

            var requiredTagIds = dto.UserChosenTags?.GetFinalSelectionAsInts() ?? [];
            if (!requiredTagIds.Any())
            {
                status.AddError("You must select at least one tag for the post.", nameof(DetailPostDto.UserChosenTags));
                return null;
            }
            var newTagsForPost = _db.Tags.Where(x => requiredTagIds.Contains(x.TagId)).ToList();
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
