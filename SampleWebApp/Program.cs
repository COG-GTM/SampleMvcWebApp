using DataLayer.DataClasses;
using SampleWebApp.Infrastructure;
using ServiceLayer.Startup;

var builder = WebApplication.CreateBuilder(args);

var hostType = builder.Configuration.GetValue("HostType", HostTypes.LocalHost);
builder.Services.AddControllersWithViews();
var connectionString = builder.Configuration.GetConnectionString(SampleWebAppDb.ConnectionStringName);
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        $"Set the {SampleWebAppDb.ConnectionStringName} connection string with user secrets or ConnectionStrings__{SampleWebAppDb.ConnectionStringName}.");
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

app.Logger.LogInformation("Starting SampleWebApp with HostType {HostType}", hostType);
ServiceLayerInitialise.InitialiseThis(app.Services, hostType != HostTypes.WebWiz);

app.Run();

public partial class Program { }
