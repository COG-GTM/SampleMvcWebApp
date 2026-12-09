SampleMvcWebApp
===============

SampleMvcWebApp is an ASP.NET Core MVC web site designed to show number of useful methods for building enterprise
 grade web applications using ASP.NET Core MVC and Entity Framework Core. It targets .NET 10 and uses
 [EfCore.GenericServices](https://github.com/JonPSmith/EfCore.GenericServices).
The code for this sample MVC web application, and the associated 
[GenericServices Framework](https://github.com/JonPSmith/GenericServices) are both an open source project 
by [Jon Smith](http://www.thereformedprogrammer.net/about-me/) 
under the [MIT licence](http://opensource.org/licenses/MIT).

This code is available as a [live web site](http://samplemvcwebapp.net/) which includes explanations 
of the code - see an example of this on the [Posts code explanation](http://samplemvcwebapp.net/Posts/CodeView) page.

The GenericService Framework is available on [GitHub](https://github.com/JonPSmith/GenericServices) and soon via NuGet (when the release is stable).

**GenericServices is now available on NuGet.**
See [NuGet Package Page](https://www.nuget.org/packages/GenericServices/) for more details.

## Running on .NET 10

Requires the .NET 10 SDK and SQL Server (for example the `mcr.microsoft.com/mssql/server:2022-latest` Docker image).

 - Set the `SampleWebAppDb` connection string with user secrets
   (`dotnet user-secrets set ConnectionStrings:SampleWebAppDb "<connection string>" --project SampleWebApp`)
   or the `ConnectionStrings__SampleWebAppDb` environment variable.
 - `dotnet build SampleWebApp.sln`
 - `ASPNETCORE_ENVIRONMENT=Development dotnet run --project SampleWebApp --urls http://localhost:5000`
   creates the database through the EF Core migrations and seeds it on first start.
 - `dotnet test SampleWebApp.sln` uses its own database: set `ConnectionStrings__SampleWebAppDbTest`
   (the database name must contain "Test").

A database created by the old EF6 version can't be upgraded by the EF Core `InitialCreate` migration; use a new database.

See [MIGRATION_NOTES.md](MIGRATION_NOTES.md) for details of the port from .NET Framework 4.5.1.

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
 - See async access using a DTO for shaping in the [PostsAsync Controller](https://github.com/JonPSmith/SampleMvcWebApp/blob/master/SampleWebApp/Controllers/PostsAsyncController.cs)
 - See normal, synchronous access directly via data class in the [Tags Controller](https://github.com/JonPSmith/SampleMvcWebApp/blob/master/SampleWebApp/Controllers/TagsController.cs)
 - See async access directly via data class in the [TagsAsync Controller](https://github.com/JonPSmith/SampleMvcWebApp/blob/master/SampleWebApp/Controllers/TagsAsyncController.cs)

### 1. Use of Dependency Injection

The GenericService framework is designed specifically to work with Dependency Injection (DI). 
DI is used throughout this web site, but specific examples are:

 - Inserting the required services into a controller by action parameter injection.
 - DI is also used for creating the GenericService etc. See Code Explanation for more information.

Note that the SampleMvcWebApp uses the built-in ASP.NET Core dependency injection container
(`[FromServices]` action parameters).
