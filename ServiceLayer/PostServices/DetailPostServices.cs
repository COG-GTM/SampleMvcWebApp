#region licence
// The MIT License (MIT)
// 
// Filename: DetailPostServices.cs
// Date Created: 2014/08/16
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
using DataLayer.DataClasses;
using GenericServices;
using StatusGeneric;

namespace ServiceLayer.PostServices
{
    /// <summary>
    /// EfCore.GenericServices has no equivalent of the old GenericServices' SetupSecondaryData, so these
    /// extension methods provide the old UpdateSetup/ResetDto/Create/Update behaviour for the DetailPost DTOs,
    /// i.e. filling in the blogger dropdown list and the tags multi-select list.
    /// </summary>
    public static class DetailPostServices
    {
        public static TDto CreateSetup<TDto>(this ICrudServices service) where TDto : DetailPostDtoBase, new()
        {
            var dto = new TDto();
            dto.SetupSecondaryData((SampleWebAppDb)service.Context);
            return dto;
        }

        /// <summary>
        /// Reads the post. Returns null if not found, with the error in the service's status.
        /// </summary>
        public static TDto UpdateSetup<TDto>(this ICrudServices service, int postId) where TDto : DetailPostDtoBase
        {
            var dto = service.ReadSingle<TDto>(postId);
            dto?.SetupSecondaryData((SampleWebAppDb)service.Context);
            return dto;
        }

        /// <summary>
        /// This resets the secondary data in the dto, e.g. when redisplaying the dto after an error
        /// </summary>
        public static TDto ResetDto<TDto>(this ICrudServices service, TDto dto) where TDto : DetailPostDtoBase
        {
            dto.SetupSecondaryData((SampleWebAppDb)service.Context);
            return dto;
        }

        public static IStatusGeneric CreatePostAndSave<TDto>(this ICrudServices service, TDto dto) where TDto : DetailPostDtoBase
        {
            var db = (SampleWebAppDb)service.Context;
            var status = dto.SetupRestOfDto(db);
            if (status.IsValid)
            {
                service.CreateAndSave(dto);
                status = service;
            }
            if (!status.IsValid)
                dto.SetupSecondaryData(db);
            return status;
        }

        public static IStatusGeneric UpdatePostAndSave<TDto>(this ICrudServices service, TDto dto) where TDto : DetailPostDtoBase
        {
            var db = (SampleWebAppDb)service.Context;
            var status = dto.SetupRestOfDto(db);
            if (status.IsValid)
            {
                service.UpdateAndSave(dto);
                status = service;
            }
            if (!status.IsValid)
                dto.SetupSecondaryData(db);
            return status;
        }

        //---------------------------------------------------
        //async versions

        public static async Task<TDto> CreateSetupAsync<TDto>(this ICrudServicesAsync service) where TDto : DetailPostDtoBase, new()
        {
            var dto = new TDto();
            await dto.SetupSecondaryDataAsync((SampleWebAppDb)service.Context);
            return dto;
        }

        public static async Task<TDto> UpdateSetupAsync<TDto>(this ICrudServicesAsync service, int postId) where TDto : DetailPostDtoBase
        {
            var dto = await service.ReadSingleAsync<TDto>(postId);
            if (dto != null)
                await dto.SetupSecondaryDataAsync((SampleWebAppDb)service.Context);
            return dto;
        }

        public static async Task<TDto> ResetDtoAsync<TDto>(this ICrudServicesAsync service, TDto dto) where TDto : DetailPostDtoBase
        {
            await dto.SetupSecondaryDataAsync((SampleWebAppDb)service.Context);
            return dto;
        }

        public static async Task<IStatusGeneric> CreatePostAndSaveAsync<TDto>(this ICrudServicesAsync service, TDto dto) where TDto : DetailPostDtoBase
        {
            var db = (SampleWebAppDb)service.Context;
            var status = await dto.SetupRestOfDtoAsync(db);
            if (status.IsValid)
            {
                await service.CreateAndSaveAsync(dto);
                status = service;
            }
            if (!status.IsValid)
                await dto.SetupSecondaryDataAsync(db);
            return status;
        }

        public static async Task<IStatusGeneric> UpdatePostAndSaveAsync<TDto>(this ICrudServicesAsync service, TDto dto) where TDto : DetailPostDtoBase
        {
            var db = (SampleWebAppDb)service.Context;
            var status = await dto.SetupRestOfDtoAsync(db);
            if (status.IsValid)
            {
                await service.UpdateAndSaveAsync(dto);
                status = service;
            }
            if (!status.IsValid)
                await dto.SetupSecondaryDataAsync(db);
            return status;
        }
    }
}
