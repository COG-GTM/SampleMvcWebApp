#region licence
// The MIT License (MIT)
// 
// Filename: DetailPostDtoSetup.cs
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
using DataLayer.DataClasses.Concrete;
using ServiceLayer.UiClasses;

namespace ServiceLayer.PostServices
{
    internal static class DetailPostDtoSetup
    {
        internal const string BloggerPrompt = "--- choose blogger ---";
        internal const string PostNotFound = "Sorry, I could not find the Post you were looking for.";

        public static void CopyFromPost(this DetailPostDto dto, Post post)
        {
            dto.PostId = post.PostId;
            dto.Title = post.Title;
            dto.Content = post.Content;
            dto.BloggerName = post.Blogger?.Name;
            dto.LastUpdated = post.LastUpdated;
            dto.BlogId = post.BlogId;
            dto.Tags = post.Tags?.ToList();
        }

        /// <summary>
        /// This sets up the dropdownlist for the possible bloggers and the MultiSelectList of tags
        /// </summary>
        public static void SetupSecondaryData(this DetailPostDto dto, IEnumerable<Blog> blogs, IEnumerable<Tag> allTags,
            IEnumerable<int> preselectedTagIds)
        {
            dto.Bloggers ??= new DropDownListType();
            dto.UserChosenTags ??= new MultiSelectListType();
            dto.Bloggers.SetupDropDownListContent(
                blogs.Select(x => new KeyValuePair<string, string>(x.Name, x.BlogId.ToString("D"))), BloggerPrompt);
            if (dto.PostId != 0)
                //there is an entry, so set the selected value to that
                dto.Bloggers.SetSelectedValue(dto.BlogId.ToString("D"));

            var tagOptions = allTags.Select(x => new KeyValuePair<string, int>(x.Name, x.TagId)).ToList();
            var preselected = preselectedTagIds.ToHashSet();
            dto.UserChosenTags.SetupMultiSelectList(tagOptions, tagOptions.Where(x => preselected.Contains(x.Value)));
        }

        public static void CopyToPost(this DetailPostDto dto, Post post, List<Tag> tags)
        {
            post.Title = dto.Title;
            post.Content = dto.Content;
            post.BlogId = dto.BlogId;
            if (post.Tags == null)
                post.Tags = tags;
            else
            {
                post.Tags.Clear();
                tags.ForEach(post.Tags.Add);
            }
        }
    }
}
