#region licence
// The MIT License (MIT)
// 
// Filename: ServiceLayerInitialise.cs
// Date Created: 2014/05/20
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
using System.Reflection;
using DataLayer.DataClasses;
using DataLayer.Startup;
using GenericServices.Configuration;
using GenericServices.Setup;
using Microsoft.Extensions.DependencyInjection;


namespace ServiceLayer.Startup
{
    /// <summary>
    /// This handles the initialisation of this layer and any other layers 
    /// </summary>
    public static class ServiceLayerInitialise
    {
        /// <summary>
        /// This registers the DbContext and the GenericServices CRUD services (ICrudServices, ICrudServicesAsync) at Startup
        /// </summary>
        /// <param name="services"></param>
        /// <param name="connectionString"></param>
        /// <param name="isAzure">true if working with azure database</param>
        public static IServiceCollection AddServiceLayer(this IServiceCollection services, string connectionString, bool isAzure)
        {
            services.AddDataLayer(connectionString, isAzure);

            var config = new GenericServicesConfig
            {
                //SampleWebAppDb validates the entities on SaveChanges (like EF6 did): this turns validation errors into status errors
                SaveChangesExceptionHandler = (ex, context) => (ex as EntityValidationException)?.ToStatus()
            };
            return services.GenericServicesSimpleSetup<SampleWebAppDb>(config, Assembly.GetAssembly(typeof(ServiceLayerInitialise)));
        }

        /// <summary>
        /// This should be called at Startup, after the services have been built
        /// </summary>
        /// <param name="context"></param>
        /// <param name="canCreateDatabase">true if the database provider allows the app to drop/create a database</param>
        /// <param name="recreateDatabase">true if the database should be deleted and recreated</param>
        public static void InitialiseThis(SampleWebAppDb context, bool canCreateDatabase, bool recreateDatabase = false)
        {

            //Place any tasks that need initialising here

            DataLayerInitialise.InitialiseThis(context, canCreateDatabase, recreateDatabase);

        }
    }
}
