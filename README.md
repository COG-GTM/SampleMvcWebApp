SampleMvcWebApp
===============

SampleMvcWebApp is an ASP.NET Core MVC web site (.NET 10) that shows a number of useful methods for building
enterprise grade web applications with Entity Framework Core and
[EfCore.GenericServices](https://github.com/JonPSmith/EfCore.GenericServices).
It was originally written for ASP.NET MVC5 / Entity Framework 6 / GenericServices by
[Jon Smith](http://www.thereformedprogrammer.net/about-me/) and is open source under the
[MIT licence](http://opensource.org/licenses/MIT). See `MIGRATION_NOTES.md` for the .NET 10 re-platform details.

## Stack

| Layer | Technology |
|---|---|
| Web | ASP.NET Core MVC (`SampleWebApp`), built-in dependency injection |
| Services | EfCore.GenericServices 10 (`ServiceLayer`), AutoMapper 14.0.0 (pinned) |
| Data | EF Core 10 on SQL Server (`DataLayer`), migrations in `DataLayer/Migrations` |
| Tests | NUnit 4 (`Tests`) against a real SQL Server database `SampleWebAppDb-Test` |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQL Server 2019+ reachable from your machine, for example a local Docker container:

```bash
docker run -d --name mssql -e ACCEPT_EULA=Y -e "MSSQL_SA_PASSWORD=<choose a password>" \
  -e MSSQL_PID=Developer -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
```

No connection string or password is committed. Provide them through environment variables
(or `dotnet user-secrets` / any other ASP.NET Core configuration source):

```bash
export ConnectionStrings__SampleWebAppDb="Server=localhost,1433;Database=SampleWebAppDb;User Id=sa;Password=<password>;TrustServerCertificate=True;MultipleActiveResultSets=True"
export ConnectionStrings__SampleWebAppDbTest="Server=localhost,1433;Database=SampleWebAppDb-Test;User Id=sa;Password=<password>;TrustServerCertificate=True;MultipleActiveResultSets=True"
```

## Build, run and test

```bash
dotnet build
ASPNETCORE_ENVIRONMENT=Development dotnet run --project SampleWebApp --urls http://localhost:5000
dotnet test
```

On startup the app applies the EF Core migrations and, if the database is empty, seeds the medium
test data set (4 blogs, 17 posts, 8 tags). `/Posts/Reset` restores that data at any time.
The tests refuse to run against any database other than `SampleWebAppDb-Test`.

Outside the Development environment the app uses HTTPS redirection, HSTS and a generic error page.

A database created by the old EF6 version (with a `TagPosts` table and no `__EFMigrationsHistory`)
cannot be upgraded in place; point the app at a new database instead.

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

 - Inserting the required services into a controller action with `[FromServices]`.
 - DI is also used for creating the GenericService etc. See Code Explanation for more information.

The services are registered with ASP.NET Core's built-in dependency injection
(see `ServiceLayer/Startup/ServiceLayerSetup.cs` and `SampleWebApp/Program.cs`).
