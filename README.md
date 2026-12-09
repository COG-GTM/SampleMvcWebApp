SampleMvcWebApp
===============

SampleMvcWebApp is an ASP.NET Core MVC web site (.NET 10) designed to show number of useful methods for building enterprise
 grade web applications using ASP.NET Core MVC, EF Core 10 and EfCore.GenericServices.

## Running it (.NET 10)

Requires the .NET 10 SDK and a SQL Server (e.g. the `mcr.microsoft.com/mssql/server:2022-latest` Docker image on localhost:1433).

```bash
dotnet build
ASPNETCORE_ENVIRONMENT=Development dotnet run --project SampleWebApp --urls http://localhost:5000
dotnet test   # uses ConnectionStrings__SampleWebAppDbTest (database name must contain "Test")
```

The app creates its database on first start; outside Development set `ConnectionStrings__SampleWebAppDb`. EF Core migrations live in `DataLayer/Migrations` (`dotnet tool restore && dotnet tool run dotnet-ef database update --project DataLayer`). The .NET 10 database is not an upgrade of a legacy EF6 database: point it at a new database. See `MIGRATION_NOTES.md` for details.

The code for this sample MVC web application, and the associated 
[GenericServices Framework](https://github.com/JonPSmith/GenericServices) are both an open source project 
by [Jon Smith](http://www.thereformedprogrammer.net/about-me/) 
under the [MIT licence](http://opensource.org/licenses/MIT).

This code is available as a [live web site](http://samplemvcwebapp.net/) which includes explanations 
of the code - see an example of this on the [Posts code explanation](http://samplemvcwebapp.net/Posts/CodeView) page.

The GenericService Framework is available on [GitHub](https://github.com/JonPSmith/GenericServices) and soon via NuGet (when the release is stable).

**GenericServices is now available on NuGet.**
See [NuGet Package Page](https://www.nuget.org/packages/GenericServices/) for more details.

**An additinal, more complex example is now available.** 
Visit [Complex.SampleMvcWebApp](http://complex.samplemvcwebapp.net/) to see more.


The specific features in the code in this example are:

### 1. Simple, but robust database services

Database accesses are normally a big part of enterprise systems build with APS.NET MVC. 
However, my experience is that creating these services in a robust and comprehensive form can lead to 
a lot of repetative code that does the same thing, but for different data. 
My aim has been to produce a generic framework that handles most of the cases, and is 
easily extensible when special handling is required. Examples of there use on this web site are:

 - See normal, synchronous access using a DTO for shaping in the [Posts Controller](https://github.com/JonPSmith/SampleMvcWebApp/blob/master/SampleWebApp/Controllers/PostsController.cs)
 - See EF Core async access using a DTO for shaping in the [PostsAsync Controller](https://github.com/JonPSmith/SampleMvcWebApp/blob/master/SampleWebApp/Controllers/PostsAsyncController.cs)
 - See normal, synchronous access directly via data class in the [Tags Controller](https://github.com/JonPSmith/SampleMvcWebApp/blob/master/SampleWebApp/Controllers/TagsController.cs)
 - See EF Core async access directly via data class in the [TagsAsync Controller](https://github.com/JonPSmith/SampleMvcWebApp/blob/master/SampleWebApp/Controllers/TagsAsyncController.cs)

### 1. Use of Dependency Injection

The GenericService framework is designed specifically to work with Dependency Injection (DI). 
DI is used throughout this web site, but specific examples are:

 - Inserting the required services into a controller by action parameter injection.
 - DI is also used for creating the GenericService etc. See Code Explanation for more information.

SampleMvcWebApp uses ASP.NET Core's built-in dependency injection; services are registered by `AddServiceLayer` in the ServiceLayer project.
