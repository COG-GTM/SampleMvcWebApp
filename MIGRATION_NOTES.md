# Migration notes: .NET Framework 4.5.1 / MVC 5 / EF6 → ASP.NET Core 8 / EF Core 8

## Target stack

| Area | Before | After |
|---|---|---|
| Framework | .NET Framework 4.5.1, non-SDK projects, `packages.config` | `net8.0` SDK-style projects (`Directory.Build.props`, `global.json` pins SDK 8.0.x) |
| Web | ASP.NET MVC 5, `Global.asax`, IIS Express | ASP.NET Core MVC on Kestrel, `Program.cs` |
| Data | EF6 6.1.3, `CreateDatabaseIfNotExists` | EF Core 8 (SQL Server), `EnsureCreated` |
| CRUD services | GenericServices 1.0.9 + GenericLibsBase | EfCore.GenericServices 8.1.0 (`ICrudServices` / `ICrudServicesAsync`) |
| DI | Autofac 3 + `Autofac.Integration.Mvc` + `DiModelBinder` (action-parameter injection) | ASP.NET Core DI + Autofac 8 modules via `Autofac.Extensions.DependencyInjection`; constructor injection |
| Bundling | `System.Web.Optimization` | `LigerShark.WebOptimizer.Core` (same bundle contents) + `asp-append-version` |
| Logging | log4net / `TraceGenericLogger` | `Microsoft.Extensions.Logging` |
| Config | `Web.config`, `Settings.settings` | `appsettings.json` (`ConnectionStrings:SampleWebAppDb`, `SampleWebApp:HostType`, `SampleWebApp:DatabaseLoginPrefix`) + `IOptions<SampleWebAppOptions>` |
| Tests | NUnit 2.6.3, `System.Web.Mvc`, EF6 | NUnit 3.14 + `Microsoft.NET.Test.Sdk` + NUnit3TestAdapter, ASP.NET Core MVC validation, EF Core |

## Running on Linux (or any OS)

```bash
docker run -d --name mssql -e ACCEPT_EULA=Y -e 'MSSQL_SA_PASSWORD=<password>' -p 127.0.0.1:1433:1433 mcr.microsoft.com/mssql/server:2022-latest

# web app (database SampleWebAppDb is created empty on first start, use Posts > Reset to load the sample data)
export ConnectionStrings__SampleWebAppDb='Server=localhost,1433;Database=SampleWebAppDb;User Id=sa;Password=<password>;TrustServerCertificate=True;MultipleActiveResultSets=True'
dotnet run --project SampleWebApp --urls http://localhost:5000

# tests use their own connection string name, so they can never wipe the app's database
export ConnectionStrings__SampleWebAppDbTest='Server=localhost,1433;Database=TestSampleWebAppDb;User Id=sa;Password=<password>;TrustServerCertificate=True;MultipleActiveResultSets=True'
dotnet test SampleWebApp.sln
```

On Windows the defaults in `appsettings.json` use `(localdb)\mssqllocaldb` (`SampleWebAppDb` for the app, `TestSampleWebAppDb` for the tests), as before. No passwords are stored in the repo.

`Microsoft.Data.SqlClient` (used by EF Core) defaults to `Encrypt=True`, unlike EF6's `System.Data.SqlClient`. An existing connection string to a server with a self-signed certificate will fail at startup unless it adds `TrustServerCertificate=True` (or `Encrypt=False`), or the server gets a trusted certificate.

## Verification results (Linux, SQL Server 2022 container)

| Check | Legacy baseline (Windows) | Migrated (Linux) |
|---|---|---|
| Build | 0 errors | `dotnet build SampleWebApp.sln`: 0 errors |
| Unit tests | NUnit 2.6.3: 54/54 | NUnit 3: 54/54 |
| Seed after Reset | 4 blogs / 17 posts / 8 tags | 4 blogs / 17 posts / 8 tags |
| HTTP smoke (61 checks, scripted with antiforgery tokens) | – | 61/61: lists, filter by blog id, create/edit/delete for blogs, posts, posts-async, tags, tags-async; validation errors (no tag, `!`/`?` in title, `sheep.` top-level error, duplicate slug, required fields); Reset; NumPosts; Delay; CodeView/Home pages; 404 for missing post |

## Decisions and intentional differences

- **SignalR / ActionRunner removed, no `ActionHub` written.** The ActionRunner bundle was commented out in `BundleConfig.cs`, no view or controller referenced `ActionRunnerComms.js` / `ActionRunnerUi.js`, and no hub existed in the repo. The scripts, the jQuery SignalR client and the SignalR/OWIN packages were deleted; `Tests/TestData/actionRunnerData - default.js` and the ActionRunner design docs in `Tests/Docs` went with them. The only "long-running" pages are `/Posts/Delay` and `/PostsAsync/Delay` (500 ms), which are kept.
- **DelegateDecompiler removed.** `DelegateDecompiler.EntityFrameworkCore8` does not exist on NuGet, and the code has no `[Computed]` properties or `.Decompile()` calls, so DelegateDecompiler was never used in queries. The calculated properties (`TagNames`, `LastUpdatedUtc`) are computed in memory after the query, as before; the smoke test checks that the Posts list shows the tag names.
- **`EfCore.GenericServices.AspNetCore` not used.** Its latest version (4.1.1) targets ASP.NET Core 2.1 and pulls in ASP.NET Core 2.1.1 packages and EfCore.GenericBizRunner. `CopyErrorsToModelState`, `ErrorsAsHtml` and the JSON error helpers are kept in `SampleWebApp/Infrastructure/ValidationHelper.cs`, now working on `IStatusGeneric`.
- **`UpdateSetup` / `ResetDto` / create setup** don't exist in EfCore.GenericServices. They are reimplemented for the post DTOs in `ServiceLayer/PostServices/DetailPostServices.cs` (sync and async), with the shared DTO code in `DetailPostDtoBase`.
- **Validation on save.** EF Core doesn't validate entities. `SampleWebAppDb.SaveChanges(Async)` validates added/modified entities (DataAnnotations, `IValidatableObject`, unique tag slug) and throws `EntityValidationException`; GenericServices turns that into an `IStatusGeneric` error, so errors still show in the form.
- **Success messages** come from EfCore.GenericServices (e.g. "Successfully updated the Tag") rather than the old GenericServices wording.
- **Lazy loading.** EF6 lazy-loaded `Post.Blogger`. App code never relied on it (DTOs are projected); `Test14ReadWriteBlogs` now uses `Include`.
- **Identity, OWIN, MarkdownSharp, Mono.Reflection, WebGrease, Antlr, Microsoft.Web.Infrastructure, log4net** removed (no code used them). ASP.NET Core Identity was not added.
- **Schema.** Table and join-column names match EF6 (`Blogs`, `Posts`, `Tags`, `TagPosts(Tag_TagId, Post_PostId)`). The database is created with `EnsureCreated` (no EF migrations), gated by `SampleWebApp:HostType` (`WebWiz` cannot create databases, as before). Untested: reusing an existing EF6-created database.
- **Bundles** are served at `/bundles/javascript.js`, `/bundles/jqueryval.js` and `/Content/css.css` (minified in all environments) instead of `/bundles/javascript?v=…`.
- **Error page** is a plain `Views/Shared/Error.cshtml` via `UseExceptionHandler` outside Development (the Developer Exception Page in Development). HSTS and HTTPS redirection are on outside Development.
- **Internals page**: the Windows-only `Available MBytes` performance counter is replaced by `GC.GetGCMemoryInfo().TotalAvailableMemoryBytes` (memory available to the .NET runtime, not free physical memory).
- **No request validation.** MVC 5 rejected form posts containing HTML markup (`<`, `>`) with an exception; ASP.NET Core has no equivalent, so such text is saved and Razor HTML-encodes it on display. The validation guide pages were updated.
- **PostsAsync has no blog-id filter**, same as the legacy app (only the sync Posts list filters).
- **Tests.** `Test11AutoFacModules` now checks the real registration path (services from `AddServiceLayer` populated into Autofac with the layer modules) and boots the web app with `WebApplicationFactory<Program>`. `Test10DiSimple` was adjusted for Autofac 8 (types without a public ctor fail when the container is built, not when resolved). `Check18TestModelStateMixedErrorsOnly` compares the JSON ignoring key order because ASP.NET Core's `ModelStateDictionary` doesn't keep insertion order. The test DB is recreated once per run (`TestDatabaseSetup`).

## Known risks / follow-ups

- **.NET 8 support ended on 10 Nov 2026.** Moving to `net10.0` is mostly a `Directory.Build.props` / package version change.
- **AutoMapper 13.0.1** (pulled in by EfCore.GenericServices 8.1.0) has DoS advisories GHSA-rvv3-g6hj-g44x, GHSA-gpwp-5797-mjff and GHSA-6vhm-j9h7-f9gh (uncontrolled recursion), fixed only in AutoMapper 15.1.4 / 16.3.0. EfCore.GenericServices 8.1.0 fails at startup with AutoMapper 16.3.0 (`MethodAccessException` on the `MapperConfiguration` ctor), so it can't be upgraded until EfCore.GenericServices supports it. The app only maps its own entity/DTO types, not user-supplied object graphs.
- Windows baseline was not re-run in this migration; the comparison uses the earlier verified baseline (54/54, 4/17/8). No SignalR progress UI existed to compare.
