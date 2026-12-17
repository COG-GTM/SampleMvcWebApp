#region licence
// The MIT License (MIT)
// 
// Filename: IDetailPostService.cs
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
using System.Threading.Tasks;
using StatusGeneric;

namespace ServiceLayer.PostServices
{
    public interface IDetailPostService
    {
        DetailPostDto GetDetail(int postId);
        DetailPostDto GetCreateDto();
        IStatusGeneric Create(DetailPostDto dto);
        IStatusGeneric Update(DetailPostDto dto);
        DetailPostDto ResetDto(DetailPostDto dto);
    }

    public interface IDetailPostServiceAsync
    {
        Task<DetailPostDtoAsync> GetDetailAsync(int postId);
        Task<DetailPostDtoAsync> GetCreateDtoAsync();
        Task<IStatusGeneric> CreateAsync(DetailPostDtoAsync dto);
        Task<IStatusGeneric> UpdateAsync(DetailPostDtoAsync dto);
        Task<DetailPostDtoAsync> ResetDtoAsync(DetailPostDtoAsync dto);
    }
}
