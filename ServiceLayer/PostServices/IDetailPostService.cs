#region licence
// The MIT License (MIT)
// 
// Filename: IDetailPostService.cs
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
using StatusGeneric;

namespace ServiceLayer.PostServices
{
    /// <summary>
    /// Handles create/edit of a Post, which needs the blogger drop-down list and the tags multi-select list
    /// </summary>
    public interface IDetailPostService
    {
        DetailPostDto GetNew();

        /// <summary>
        /// Returns null if the post was not found
        /// </summary>
        DetailPostDto GetForEdit(int postId);

        /// <summary>
        /// Re-populates the lists, keeping the user's selections. Used when the dto is redisplayed after errors.
        /// </summary>
        DetailPostDto ResetDto(DetailPostDto dto);

        IStatusGeneric Create(DetailPostDto dto);

        IStatusGeneric Update(DetailPostDto dto);
    }
}
