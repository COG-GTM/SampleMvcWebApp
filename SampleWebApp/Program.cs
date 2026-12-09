#region licence
// The MIT License (MIT)
// 
// Filename: Program.cs
// Date Created: 2026/12/08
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
using SampleWebApp.Infrastructure;
using ServiceLayer.Startup;

var builder = WebApplication.CreateBuilder(args);

var hostType = builder.Configuration.GetValue("HostType", HostTypes.NotSet);
var connectionString = builder.Configuration.GetConnectionString("SampleWebAppDb");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "No connection string 'SampleWebAppDb' found. Set it in appsettings.Development.json or the ConnectionStrings__SampleWebAppDb environment variable.");

builder.Services.AddControllersWithViews();
builder.Services.AddServiceLayer(connectionString, hostType == HostTypes.Azure);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

//WebWiz does not allow drop/create database
ServiceLayerInitialise.InitialiseThis(app.Services, hostType != HostTypes.WebWiz);

app.Run();

public partial class Program { }
