#region licence
// The MIT License (MIT)
// 
// Filename: TestDb.cs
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
using System;
using DataLayer.DataClasses;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Tests.Helpers
{
    internal static class TestDb
    {
        public const string DatabaseName = "SampleWebAppDb-Test";

        private static readonly Lazy<string> TestConnectionString = new Lazy<string>(ReadConnectionString);

        public static string ConnectionString => TestConnectionString.Value;

        public static SampleWebAppDb CreateContext()
        {
            return new SampleWebAppDb(new DbContextOptionsBuilder<SampleWebAppDb>()
                .UseSqlServer(ConnectionString)
                .Options);
        }

        private static string ReadConnectionString()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.Test.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var connectionString = config.GetConnectionString("SampleWebAppDbTest");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException(
                    "No test connection string: set ConnectionStrings__SampleWebAppDbTest or Tests/appsettings.Test.json.");

            var database = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
            if (database != DatabaseName)
                throw new InvalidOperationException(
                    $"The test connection string must use the database '{DatabaseName}', not '{database}'.");

            return connectionString;
        }
    }
}
