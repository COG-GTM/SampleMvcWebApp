using Autofac;
using Autofac.Extensions.DependencyInjection;
using DataLayer.DataClasses;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SampleWebApp.Infrastructure;
using ServiceLayer.Startup;

var builder = WebApplication.CreateBuilder(args);

var optionsSection = builder.Configuration.GetSection(SampleWebAppOptions.SectionName);
var webAppOptions = optionsSection.Get<SampleWebAppOptions>() ?? new SampleWebAppOptions();
builder.Services.Configure<SampleWebAppOptions>(optionsSection);

builder.Services.AddControllersWithViews();
builder.Services.AddWebOptimizer(pipeline =>
{
    pipeline.AddJavaScriptBundle("/bundles/javascript.js", "Scripts/jquery-1.10.2.js", "Scripts/bootstrap.js", "Scripts/respond.js");
    pipeline.AddJavaScriptBundle("/bundles/jqueryval.js", "Scripts/jquery.validate.js", "Scripts/jquery.validate.unobtrusive.js");
    pipeline.AddCssBundle("/Content/css.css", "Content/bootstrap.css", "Content/Site.css");
});

//This registers the ServiceLayer, whose job it is to register any of the lower layers
builder.Services.AddServiceLayer(
    builder.Configuration.GetConnectionString(SampleWebAppDb.NameOfConnectionString),
    webAppOptions.HostType == HostTypes.Azure);

//Autofac is used to register any classes in the lower layers that implement interfaces defined in those layers
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(container => container.RegisterModule(new ServiceLayerModule()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    ServiceLayerInitialise.InitialiseThis(scope.ServiceProvider.GetRequiredService<SampleWebAppDb>(), webAppOptions.CanCreateDatabase);
    app.Logger.LogInformation("Started SampleWebApp. Host type = {HostType}", webAppOptions.HostType);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseWebOptimizer();
app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public partial class Program { }
