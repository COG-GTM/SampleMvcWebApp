#region licence
// The MIT License (MIT)
// 
// Filename: DetailPostService.cs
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
            var dto = new DetailPostDto();
            SetupSecondaryData(dto, new int[0]);
            return dto;
        }

        public DetailPostDto GetForEdit(int postId)
        {
            var dto = _db.Posts.AsNoTracking()
                .Where(x => x.PostId == postId)
                .Select(x => new DetailPostDto
                {
                    PostId = x.PostId,
                    Title = x.Title,
                    Content = x.Content,
                    BloggerName = x.Blogger.Name,
                    LastUpdated = x.LastUpdated,
                    BlogId = x.BlogId,
                    Tags = x.Tags.ToList()
                })
                .SingleOrDefault();
            if (dto == null)
                return null;

            SetupSecondaryData(dto, dto.Tags.Select(x => x.TagId));
            dto.Bloggers.SetSelectedValue(dto.BlogId.ToString("D"));
            return dto;
        }

        public DetailPostDto ResetDto(DetailPostDto dto)
        {
            var selectedBlogger = dto.Bloggers?.SelectedValue;
            var selectedTags = dto.UserChosenTags?.FinalSelection;
            var selectedTagIds = (selectedTags ?? new string[0])
                .Select(x => int.TryParse(x, out var id) ? id : 0).ToList();
            dto.Bloggers = new UiClasses.DropDownListType();
            dto.UserChosenTags = new UiClasses.MultiSelectListType();
            SetupSecondaryData(dto, selectedTagIds);
            dto.Bloggers.SelectedValue = selectedBlogger;
            dto.UserChosenTags.FinalSelection = selectedTags;
            return dto;
        }

        public IStatusGeneric Create(DetailPostDto dto)
        {
            var status = new StatusGenericHandler();
            var tags = CheckBloggerAndGetTags(dto, status);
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
            return SaveAndSetMessage(status, "Successfully created a Post");
        }

        public IStatusGeneric Update(DetailPostDto dto)
        {
            var status = new StatusGenericHandler();
            var post = _db.Posts.Include(x => x.Tags).SingleOrDefault(x => x.PostId == dto.PostId);
            if (post == null)
                return status.AddError("Could not find the post you were editing. Did another user delete it?");

            var tags = CheckBloggerAndGetTags(dto, status);
            if (status.HasErrors)
                return status;

            post.Title = dto.Title;
            post.Content = dto.Content;
            post.BlogId = dto.BlogId;
            post.Tags.Clear();
            foreach (var tag in tags)
                post.Tags.Add(tag);
            _db.Entry(post).Property(x => x.LastUpdated).IsModified = true;
            return SaveAndSetMessage(status, "Successfully updated the Post");
        }

        //---------------------------------------------------
        //private helpers

        private void SetupSecondaryData(DetailPostDto dto, IEnumerable<int> preselectedTagIds)
        {
            dto.Bloggers.SetupDropDownListContent(
                _db.Blogs.AsNoTracking().ToList()
                    .Select(x => new KeyValuePair<string, string>(x.Name, x.BlogId.ToString("D"))),
                "--- choose blogger ---");
            var allTagOptions = _db.Tags.AsNoTracking().ToList()
                .Select(x => new KeyValuePair<string, int>(x.Name, x.TagId)).ToList();
            dto.UserChosenTags.SetupMultiSelectList(
                allTagOptions,
                allTagOptions.Where(x => preselectedTagIds.Contains(x.Value)));
        }

        private List<Tag> CheckBloggerAndGetTags(DetailPostDto dto, StatusGenericHandler status)
        {
            var blogId = dto.Bloggers?.SelectedValueAsInt;
            if (blogId == null)
                status.AddError("The blogger was not selected. You must do that before the post can be saved.", nameof(DetailPostDto.Bloggers));
            else if (_db.Blogs.Find((int)blogId) == null)
                status.AddError("Could not find the blogger you selected. Did another user delete it?", nameof(DetailPostDto.Bloggers));
            else
                dto.BlogId = (int)blogId;

            var requiredTagIds = dto.UserChosenTags?.GetFinalSelectionAsInts() ?? new int[0];
            if (!requiredTagIds.Any())
            {
                status.AddError("You must select at least one tag for the post.", nameof(DetailPostDto.UserChosenTags));
                return null;
            }

            var tags = _db.Tags.Where(x => requiredTagIds.Contains(x.TagId)).ToList();
            if (tags.Count != requiredTagIds.Distinct().Count())
            {
                status.AddError("Could not find one of the tags. Did another user delete it?", nameof(DetailPostDto.UserChosenTags));
                return null;
            }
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
