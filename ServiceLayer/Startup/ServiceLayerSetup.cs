#region licence
// The MIT License (MIT)
// 
// Filename: ServiceLayerSetup.cs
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
using System;
using System.ComponentModel.DataAnnotations;
using DataLayer.DataClasses;
using GenericServices.Configuration;
using GenericServices.Setup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServiceLayer.BlogServices;
using ServiceLayer.PostServices;
using StatusGeneric;

namespace ServiceLayer.Startup
{
    public static class ServiceLayerSetup
    {
        /// <summary>
        /// This registers the database, EfCore.GenericServices and the services in this layer
        /// </summary>
        /// <param name="services"></param>
        /// <param name="connectionString">connection string for the SampleWebAppDb database</param>
        /// <param name="isAzure">true if working with azure database (turns on the retry execution strategy)</param>
        public static IServiceCollection AddServiceLayer(this IServiceCollection services, string connectionString, bool isAzure)
        {
            services.AddDbContext<SampleWebAppDb>(options => options.UseSqlServer(connectionString, sqlOptions =>
            {
                if (isAzure)
                    sqlOptions.EnableRetryOnFailure();
            }));

            services.GenericServicesSimpleSetup<SampleWebAppDb>(new GenericServicesConfig
            {
                DirectAccessValidateOnSave = true,
                DtoAccessValidateOnSave = true,
                SaveChangesExceptionHandler = ValidationExceptionToStatus
            }, typeof(BlogListDto).Assembly);

            services.AddScoped<IDetailPostService, DetailPostService>();
            services.AddScoped<IDetailPostServiceAsync, DetailPostServiceAsync>();
            return services;
        }

        private static IStatusGeneric ValidationExceptionToStatus(Exception exception, DbContext context)
        {
            if (exception is not ValidationException validationException)
                return null;

            var status = new StatusGenericHandler();
            status.AddValidationResult(validationException.ValidationResult);
            return status;
        }
    }
}
