#region licence
// The MIT License (MIT)
// 
// Filename: TestDbHelper.cs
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
using System;
using DataLayer.DataClasses;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Tests.Helpers
{
    public static class TestDbHelper
    {
        public const string ConnectionStringEnvironmentVariable = "ConnectionStrings__SampleWebAppDbTest";
        public const string DefaultDatabaseName = "SampleWebAppDb-Test";

        private static readonly Lazy<string> LazyConnectionString = new Lazy<string>(FormConnectionString);

        private static readonly Lazy<DbContextOptions<SampleWebAppDb>> LazyOptions = new Lazy<DbContextOptions<SampleWebAppDb>>(
            () => new DbContextOptionsBuilder<SampleWebAppDb>().UseSqlServer(ConnectionString).Options);

        public static string ConnectionString => LazyConnectionString.Value;

        public static DbContextOptions<SampleWebAppDb> Options => LazyOptions.Value;

        private static string FormConnectionString()
        {
            var connectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException(
                    $"Set {ConnectionStringEnvironmentVariable} to the SQL Server connection string for the test database (e.g. Database={DefaultDatabaseName}).");

            var builder = new SqlConnectionStringBuilder(connectionString);
            if (string.IsNullOrEmpty(builder.InitialCatalog))
                builder.InitialCatalog = DefaultDatabaseName;
            if (!builder.InitialCatalog.Contains("Test", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"The tests delete all rows, so the database name must contain 'Test'; '{builder.InitialCatalog}' does not.");
            return builder.ConnectionString;
        }
    }
}
