#region licence
// The MIT License (MIT)
// 
// Filename: ServiceLayerServiceCollectionExtensions.cs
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
using System.Linq;
using DataLayer.DataClasses;
using DataLayer.DataClasses.Concrete;
using DataLayer.Startup;
using GenericServices.Configuration;
using GenericServices.Setup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServiceLayer.PostServices;
using StatusGeneric;

namespace ServiceLayer.Startup
{
    public static class ServiceLayerServiceCollectionExtensions
    {
        /// <summary>
        /// This registers all items in service layer and below
        /// </summary>
        public static IServiceCollection AddServiceLayer(this IServiceCollection services, string connectionString, bool isAzure)
        {
            services.AddDataLayer(connectionString, isAzure);
            services.GenericServicesSimpleSetup<SampleWebAppDb>(
                new GenericServicesConfig
                {
                    DirectAccessValidateOnSave = true,
                    DtoAccessValidateOnSave = true,
                    BeforeSaveChanges = CheckTagSlugsAreUnique
                },
                typeof(ServiceLayerServiceCollectionExtensions).Assembly);
            services.AddScoped<IDetailPostService, DetailPostService>();
            services.AddScoped<IDetailPostServiceAsync, DetailPostServiceAsync>();
            return services;
        }

        private static IStatusGeneric CheckTagSlugsAreUnique(DbContext context)
        {
            var status = new StatusGenericHandler();
            var tags = context.Set<Tag>();
            foreach (var tagToCheck in context.ChangeTracker.Entries<Tag>()
                         .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified)
                         .Select(e => e.Entity).ToList())
            {
                if (tagToCheck.Slug != null && tags.Any(x => x.TagId != tagToCheck.TagId && x.Slug == tagToCheck.Slug))
                    status.AddError(
                        $"The Slug on tag '{tagToCheck.Name}' must be unique and is already being used.", nameof(Tag.Slug));
            }
            return status;
        }
    }
}
