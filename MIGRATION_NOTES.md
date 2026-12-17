# SampleMvcWebApp → ASP.NET Core MVC / .NET 10 migration notes

## 1. Target stack
| Concern | Legacy (.NET Framework 4.5.1) | Target (.NET 10) |
|---|---|---|
| Project format | old-style csproj + packages.config | SDK-style csproj + PackageReference, `net10.0` |
| Web | ASP.NET MVC 5.2.3, Global.asax, Web.config | ASP.NET Core MVC (`Microsoft.NET.Sdk.Web`), `Program.cs`, `appsettings.json` |
| Data | Entity Framework 6.1.3 | EF Core 10 (`Microsoft.EntityFrameworkCore.SqlServer`, `.Design`), migrations |
| CRUD library | GenericServices 1.0.9 / GenericLibsBase 1.0.1 / DelegateDecompiler | EfCore.GenericServices 10.0.0 (`ICrudServices`/`ICrudServicesAsync`) |
| Mapping | AutoMapper 4.2.1 | AutoMapper **14.0.0** (pinned, see §10) |
| DI | Autofac 3.5 + Autofac.Mvc5 + `DiModelBinder` | built-in `IServiceCollection`, `[FromServices]` action params |
| Logging | log4net 2.0.3 via GenericLibsBase logger | `Microsoft.Extensions.Logging` |
| Bundling | System.Web.Optimization | static files in `wwwroot`, explicit `<script>`/`<link>` + `asp-append-version` |
| Auth | ASP.NET Identity 2 / OWIN packages referenced, **no code uses them** | removed (no auth in the app) |
| Realtime | SignalR 2 packages referenced, **no hub or client script used** (only a commented bundle line) | removed |
| Tests | NUnit 2.6.3, Moq 4.2 | NUnit 4, Microsoft.NET.Test.Sdk, current Moq |

## 2. Affected files (System.Web / infrastructure coupling)
- `SampleWebApp/Global.asax(.cs)`, `App_Start/{BundleConfig,FilterConfig,RouteConfig}.cs` → `Program.cs`
- `SampleWebApp/Web*.config`, `Views/Web.config`, `Properties/Settings.*`, `Log4Net.xml` → `appsettings*.json`, `Views/_ViewImports.cshtml`
- `SampleWebApp/Infrastructure/{AutofacDi,DiModelBinder,WebUiInitialise,Log4NetGenericLogger,TraceGenericLogger,JsonNetResult}.cs` → removed / replaced by `Program.cs`
- `SampleWebApp/Infrastructure/ValidationHelper.cs` → ported to Core `ModelStateDictionary` + `IStatusGeneric`
- All 6 controllers (`System.Web.Mvc`, GenericServices interfaces as action params, `MvcHtmlString`)
- `DataLayer/DataClasses/{SampleWebAppDb,EfConfiguration}.cs`, `DataLayer/Startup/*`, `ServiceLayer/**`, `BizLayer/Startup/*`
- `Tests/**` (Autofac tests, EF6 ctor usage, MVC `ModelStateDictionary`)

## 2a. Planned PRs
Sub-task A (DataLayer/BizLayer/ServiceLayer on EF Core 10 + EfCore.GenericServices + built-in DI), B (SampleWebApp on ASP.NET Core MVC), C (Tests on NUnit 4), each into this integration branch; the integration PR → `master` adds the .sln/README cleanup and the recorded E2E run. ASP.NET Identity 2/OWIN is removed rather than ported to ASP.NET Core Identity because no code uses it (§1).

## 3. Legacy baseline (master, Windows, verified previously)
Builds with 0 errors; NUnit 2.6.3 54/54; all UI flows pass; DB starts empty and is seeded via `/Posts/Reset` to 4 blogs / 17 posts / 8 tags (2 of the XML's 10 tags are unreferenced, expected); no Blog Details page; Post Create's Bloggers/Tags labels have a pre-existing a11y warning.

## 10. Verified facts / gotchas
- Pin AutoMapper 14.0.0: 15.x/16.x throw `MethodAccessException` inside EfCore.GenericServices 10. NU1903 restore warning accepted.
- EfCore.GenericServices namespaces: `GenericServices.Configuration` (`GenericServicesConfig`), `GenericServices.Setup` (`GenericServicesSimpleSetup`), `StatusGeneric` (`IStatusGeneric`).
- `@Html.Label("Tags", htmlAttributes: ...)` won't compile in Core; `EditorFor(m => m.Title)` emits no `data-val-*` because of the `ViewBag.Title` collision → use `<input asp-for="Title">`.
- Core's validation visitor reads computed getters, so `TagNames => Tags.Select(...)` 500s on POST → `(Tags ?? []).Select(...)`.
- A failed `CreateAndSave`/`UpdateAndSave` leaves the entity tracked → `ChangeTracker.Clear()` before re-reading.
- Success messages use EfCore.GenericServices wording (expected difference from legacy).
- An EF6-created database (`TagPosts` join table, no `__EFMigrationsHistory`) cannot be upgraded by `InitialCreate` → point the app at a new database.
- Local SQL Server: `docker start mssql 2>/dev/null || docker run -d --name mssql -e ACCEPT_EULA=Y -e 'MSSQL_SA_PASSWORD=...' -e MSSQL_PID=Developer -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest`. No password is committed: `appsettings.json` ships an empty connection string and the app reads `SampleWebAppDb` from user secrets or `ConnectionStrings__SampleWebAppDb` (startup fails fast when it is empty).
- Tag slug uniqueness lives in `Tag : IValidatableObject` and reads the `DbContext` from `ValidationContext.GetService(typeof(DbContext))` (EfCore.GenericServices supplies it; `SaveChangesWithChecking` does the same), so `ICrudServices.CreateAndSave`/`UpdateAndSave` return the legacy slug error instead of throwing `DbUpdateException` on `IX_Tags_Slug`.
- An explicit `Microsoft.Extensions.Logging.Abstractions` 10.0.0 next to EF Core 10.0.x fails restore with NU1605 (downgrade) → rely on the transitive reference.
- `dotnet new tool-manifest` (SDK 10) writes `dotnet-tools.json` at the repo root; move it to `.config/`.
- `dotnet sln add` rewrites every project with x64/x86 platform rows → add the project block and `Any CPU` rows by hand to keep the .sln diff small.
- `PerformanceCounter` (Home/Internals) is Windows-only → `GC.GetGCMemoryInfo().TotalAvailableMemoryBytes`.
- `Error.cshtml`'s `@model System.Web.Mvc.HandleErrorInfo` has no Core equivalent → drop the model; bundles → explicit `<link>`/`<script>` tags under `wwwroot` (`~/Content`, `~/Scripts`).
- `Posts/Reset` reseeds with new identity values, so scripted POSTs must read Blog/Tag ids from the form instead of hard-coding 1..4.
- Tests: NUnit 4 moved `CollectionAssert`/`Assert.AreEqual`/`Assert.GreaterOrEqual` to `NUnit.Framework.Legacy` → use `Assert.That(..., Is.EquivalentTo/GreaterThanOrEqualTo(...))`; `[TestFixtureSetUp]` → `[OneTimeSetUp]`, DB migration once per run in a `[SetUpFixture]`.
- Tests read only `ConnectionStrings__SampleWebAppDbTest` (required, e.g. database `SampleWebAppDb-Test`) and refuse a database name without `Test`, because `ResetBlogs` deletes all rows.
- The Post↔Tag join is an implicit EF Core many-to-many (no CLR type, no `TagPosts`) → count links with `db.Set<Dictionary<string, object>>(joinEntityType.Name)` instead of raw SQL.
- `Take(n)` without `OrderBy` returns a different row set from SQL Server per query → order before comparing.
- `System.Text.Json` escapes `'` as `\u0027` in `JsonResult.Value` serialisation; Core's object validator, like MVC 5, only runs `IValidatableObject.Validate` when all property attributes pass.
- Tests: EF Core has no lazy loading, so `Post.Blogger` is null without `.Include(x => x.Blogger)` and an unloaded collection is null or empty (EF6 relied on `virtual` lazy loading).
- Tests: re-adding an `AsNoTracking()` entity with its key still set fails on the identity column (EF6 ignored the key on `Add`) → set `PostId = 0` first.
- Tests: NUnit 4 dropped `Assert.Fail(format, args)` → interpolated message; legacy `TimeSpan.Milliseconds` (component, 0–999) checks → `TotalMilliseconds`.
- Tests: MVC 5 `DefaultModelBinder` validation → `IObjectModelValidator` from `AddMvcCore().AddDataAnnotations()` with an `ActionContext`; it gives the same `ModelState` keys (`""` for model-level errors).
- Tests: `WebApplicationFactory<Program>` runs `Program` in `Development`, which loads the app's user-secrets connection string → `TestWebApplicationFactory` sets `ConnectionStrings:SampleWebAppDb` to the test database with both `UseSetting` and `ConfigureAppConfiguration`, and `Test11DiServiceSetup` asserts the resolved `SampleWebAppDb` points at it.
- Tag slugs must match the legacy alphanumeric rule, so scripted POSTs need slugs like `webtag` (`web-tag` returns the Slug field error).

## 11. BINDING cross-project API contract
All three workstreams code against exactly these signatures. Deviations must be minimal and listed in the PR description.

### DataLayer (namespace `DataLayer.DataClasses`, `DataLayer.DataClasses.Concrete`, `DataLayer.Startup`)
```csharp
public class Blog  { int BlogId; string Name; string EmailAddress; ICollection<Post> Posts; }      // same DataAnnotations as legacy
public class Post : TrackUpdate, IValidatableObject { int PostId; string Title; string Content; int BlogId; Blog Blogger; ICollection<Tag> Tags; }
public class Tag   { int TagId; string Slug; string Name; ICollection<Post> Posts; }               // unique index on Slug
public abstract class TrackUpdate { DateTime LastUpdated { get; protected set; } internal void UpdateTrackingInfo(); }

public class SampleWebAppDb : DbContext
{
    public const string ConnectionStringName = "SampleWebAppDb";
    public SampleWebAppDb(DbContextOptions<SampleWebAppDb> options);
    public DbSet<Blog> Blogs; public DbSet<Post> Posts; public DbSet<Tag> Tags;
    public override int SaveChanges();                                   // + SaveChangesAsync(CancellationToken): calls TrackUpdate.UpdateTrackingInfo on Added/Modified
    public IStatusGeneric SaveChangesWithChecking();                     // DataAnnotations + IValidatableObject + Slug-uniqueness check; saves only if valid
    public Task<IStatusGeneric> SaveChangesWithCheckingAsync();
}
// Slug uniqueness error: member "Slug", message $"The Slug on tag '{tag.Name}' must be unique and is already being used."
// Post<->Tag is an EF Core skip-navigation many-to-many. Blog->Posts cascade delete.

public enum TestDataSelection { Small = 0, Medium = 1 }
public static class DataLayerInitialise
{
    public static void InitialiseThis(SampleWebAppDb db, bool canCreateDatabase); // canCreateDatabase: db.Database.Migrate(), then seed Medium if Blogs is empty
    public static void ResetBlogs(SampleWebAppDb db, TestDataSelection selection); // transactional: CreateExecutionStrategy().Execute(() => { using var tx = BeginTransaction(); ... })
}
public static class DataLayerServiceCollectionExtensions
{
    public static IServiceCollection AddDataLayer(this IServiceCollection services, string connectionString, bool isAzure); // AddDbContext<SampleWebAppDb>(UseSqlServer; EnableRetryOnFailure when isAzure)
}
```
Migrations live in `DataLayer/Migrations` (`InitialCreate`), created with the local tool in `.config/dotnet-tools.json` (`dotnet tool run dotnet-ef migrations add InitialCreate --project DataLayer --output-dir Migrations`). DataLayer contains an `IDesignTimeDbContextFactory<SampleWebAppDb>`.

### ServiceLayer (namespace `ServiceLayer.*`)
```csharp
public static class ServiceLayerServiceCollectionExtensions   // ServiceLayer.Startup
{
    public static IServiceCollection AddServiceLayer(this IServiceCollection services, string connectionString, bool isAzure);
    // AddDataLayer + EfCore.GenericServices (GenericServicesSimpleSetup<SampleWebAppDb>, scans ServiceLayer assembly) => ICrudServices, ICrudServicesAsync
    // + IDetailPostService / IDetailPostServiceAsync (scoped)
}
public static class ServiceLayerInitialise { public static void InitialiseThis(IServiceProvider services, bool canCreateDatabase); } // creates a scope, calls DataLayerInitialise.InitialiseThis

// List DTOs (ILinkToEntity<T>), names/properties unchanged from legacy:
BlogListDto  : ILinkToEntity<Blog> { int BlogId; string Name; string EmailAddress; int PostsCount; }
TagListDto   : ILinkToEntity<Tag>  { int TagId; string Name; string Slug; int PostsCount; }
SimplePostDto      : ILinkToEntity<Post> { int PostId; int BlogId; string BloggerName; string Title; ICollection<Tag> Tags; DateTime LastUpdated; DateTime LastUpdatedUtc; string TagNames; }
SimplePostDtoAsync : ILinkToEntity<Post> { same minus BlogId }

// Post create/edit/detail
public class DetailPostDto { int PostId; string Title; string Content; string BloggerName; DateTime LastUpdated; int BlogId; ICollection<Tag> Tags;
                             DropDownListType Bloggers; MultiSelectListType UserChosenTags; DateTime LastUpdatedUtc; string TagNames; }   // same attributes as legacy
public class DetailPostDtoAsync : DetailPostDto { }
public interface IDetailPostService
{
    DetailPostDto GetDetail(int postId);          // null if not found; Bloggers/UserChosenTags populated
    DetailPostDto GetCreateDto();
    IStatusGeneric Create(DetailPostDto dto);     // errors on "Bloggers" / "UserChosenTags" with legacy messages, plus entity validation
    IStatusGeneric Update(DetailPostDto dto);
    DetailPostDto ResetDto(DetailPostDto dto);    // re-populates the two lists, keeping the user's selections
}
public interface IDetailPostServiceAsync          // same, returning Task<...>, typed on DetailPostDtoAsync:
{ Task<DetailPostDtoAsync> GetDetailAsync(int); Task<DetailPostDtoAsync> GetCreateDtoAsync(); Task<IStatusGeneric> CreateAsync(DetailPostDtoAsync);
  Task<IStatusGeneric> UpdateAsync(DetailPostDtoAsync); Task<DetailPostDtoAsync> ResetDtoAsync(DetailPostDtoAsync); }
// DropDownListType / MultiSelectListType: unchanged (ServiceLayer.UiClasses).
```
Blogs and Tags create/edit/delete, and Post delete, use `ICrudServices`/`ICrudServicesAsync` directly with the entity classes.

### SampleWebApp (namespace `SampleWebApp.Infrastructure`)
```csharp
public static class ValidationHelper
{
    public static void CopyErrorsToModelState<T>(this IStatusGeneric status, ModelStateDictionary modelState, T displayDto);
    public static void CopyErrorsToModelState(this IStatusGeneric status, ModelStateDictionary modelState);
    public static JsonResult ReturnModelErrorsAsJson(this ModelStateDictionary modelState);
    public static JsonResult ReturnErrorsAsJson<T>(this IStatusGeneric status, T displayDto);
}
public partial class Program { }   // for WebApplicationFactory in tests
```
Config: `ConnectionStrings:SampleWebAppDb`, `HostType` (`LocalHost` | `WebWiz` | `Azure`; `canCreateDatabase = HostType != WebWiz`, `isAzure = HostType == Azure`).

### Tests
Read `ConnectionStrings__SampleWebAppDbTest` (required; e.g. database `SampleWebAppDb-Test` on the dev container); never the app's `ConnectionStrings__SampleWebAppDb`.
- `ResetBlogs` uses `ExecuteDelete` (Posts → Tags → Blogs; `PostTag` rows cascade) which bypasses the change tracker → `ChangeTracker.Clear()` first; the user transaction must sit inside `strategy.Execute` or `EnableRetryOnFailure` (Azure) throws.
- `dotnet-ef` uses `SampleWebAppDbDesignTimeFactory`, which reads `ConnectionStrings__SampleWebAppDb` (falls back to a passwordless localhost string, fine for `migrations add`).
- Web (Task B): static files are case-sensitive on Linux; legacy bundle referenced `~/Content/site.css` but the file is `Site.css` → reference the exact name in `_Layout`.
- Web (Task B): Core `ModelStateDictionary` enumerates keys in ordinal (prefix-tree) order, not insertion order, and `Keys` has no `Count` property → tests on `ReturnModelErrorsAsJson` must be key-order independent and use `Keys.Count()`.
- Web (Task B): `<form asp-action=... method="post">` emits the antiforgery token itself; drop the old `@Html.AntiForgeryToken()`. The form tag helper keeps the ambient `id`, so `asp-action="Edit"` posts to `/X/Edit/{id}`.
- Web (Task B): `ResetBlogs` does not reseed identities, so Blog/Tag/Post ids change after `Posts/Reset` → curl/E2E scripts must read ids from the page (e.g. Posts/Create `<option value>`), never hard-code `1`.
- Web (Task B): `DetailPostDto.Title` has no `[Required]` (legacy too); an empty title is only reported by entity validation, so it is hidden while the "blogger not selected"/"select at least one tag" errors are present.
- Web (Task B): label the post dropdown/listbox with `<label asp-for="Bloggers.SelectedValue">` / `<label asp-for="UserChosenTags.FinalSelection">` so `for` matches the rendered select ids.

## 13. Recorded E2E (integration PR #124)
One browser run on a fresh `SampleWebAppDb-E2E` database (SQL Server 2022): seed 4 blogs / 17 posts / 8 tags; tag and post create/edit/delete; blog create/edit; duplicate slug rejected on `Slug`; Posts › Reset back to 17; edit persisted across an app restart. Recording is linked in the PR #124 comment.
