#region licence
// The MIT License (MIT)
// 
// Filename: DetailPostSetup.cs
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
using DataLayer.DataClasses.Concrete;
using ServiceLayer.UiClasses;

namespace ServiceLayer.PostServices
{
    internal static class DetailPostSetup
    {
        public const string BloggerNotSelected = "The blogger was not selected. You must do that before the post can be saved.";
        public const string BloggerNotFound = "Could not find the blogger you selected. Did another user delete it?";

        public static T CopyPostToDto<T>(Post post, T dto) where T : DetailPostDto
        {
            dto.PostId = post.PostId;
            dto.Title = post.Title;
            dto.Content = post.Content;
            dto.BloggerName = post.Blogger?.Name;
            dto.LastUpdated = post.LastUpdated;
            dto.BlogId = post.BlogId;
            dto.Tags = post.Tags;
            return dto;
        }

        /// <summary>
        /// This sets up the dropdownlist for the possible bloggers and the MultiSelectList of tags
        /// </summary>
        public static void SetupSecondaryData(DetailPostDto dto, IEnumerable<Blog> blogs, IEnumerable<Tag> tags,
            IEnumerable<int> preselectedTagIds)
        {
            dto.Bloggers.SetupDropDownListContent(
                blogs.Select(x => new KeyValuePair<string, string>(x.Name, x.BlogId.ToString("D"))),
                "--- choose blogger ---");
            if (dto.PostId != 0)
                //there is an entry, so set the selected value to that
                dto.Bloggers.SetSelectedValue(dto.BlogId.ToString("D"));

            var allTags = tags.Select(x => new KeyValuePair<string, int>(x.Name, x.TagId)).ToList();
            var selectedIds = preselectedTagIds.ToList();
            dto.UserChosenTags.SetupMultiSelectList(allTags, allTags.Where(x => selectedIds.Contains(x.Value)));
        }

        /// <summary>
        /// This re-populates the two lists after a failed create/update, keeping the user's selections
        /// </summary>
        public static void ResetDto(DetailPostDto dto, IEnumerable<Blog> blogs, IEnumerable<Tag> tags)
        {
            var selectedBlogger = dto.Bloggers?.SelectedValue;
            var selectedTagIds = dto.UserChosenTags?.GetFinalSelectionAsInts() ?? [];
            dto.Bloggers = new DropDownListType();
            dto.UserChosenTags = new MultiSelectListType();
            SetupSecondaryData(dto, blogs, tags, selectedTagIds);
            if (selectedBlogger != null)
                dto.Bloggers.SetSelectedValue(selectedBlogger);
        }

        public static string CheckTags(int[] requiredTagIds, List<Tag> foundTags)
        {
            if (!requiredTagIds.Any())
                return "You must select at least one tag for the post.";
            if (requiredTagIds.Distinct().Count() != foundTags.Count)
                return "Could not find one of the tags. Did another user delete it?";
            return null;
        }
    }
}
