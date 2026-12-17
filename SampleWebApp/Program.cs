using System;
using DataLayer.DataClasses;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SampleWebApp.Infrastructure;
using ServiceLayer.Startup;

var builder = WebApplication.CreateBuilder(args);

var hostType = builder.Configuration.GetValue(WebUiInitialise.HostTypeConfigName, HostTypes.NotSet);
var connectionString = builder.Configuration.GetConnectionString(SampleWebAppDb.ConnectionStringName);
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        $"Connection string '{SampleWebAppDb.ConnectionStringName}' is not set. " +
        $"Set it in user secrets, appsettings.Development.json or the ConnectionStrings__{SampleWebAppDb.ConnectionStringName} environment variable.");

builder.Services.AddControllersWithViews();
builder.Services.AddServiceLayer(connectionString, hostType == HostTypes.Azure);

var app = builder.Build();

ServiceLayerInitialise.InitialiseThis(app.Services, hostType != HostTypes.WebWiz);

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

app.Run();

public partial class Program { }
