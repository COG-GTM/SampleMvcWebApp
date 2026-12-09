# SampleMvcWebApp → ASP.NET Core MVC / .NET 10 migration notes

## 1. Target stack
| Layer | Legacy (master) | Target |
|---|---|---|
| Runtime | .NET Framework 4.5.1 | net10.0 (SDK-style projects) |
| Web | ASP.NET MVC 5, Global.asax, App_Start, Web.config | ASP.NET Core MVC, `Program.cs` minimal hosting, appsettings*.json |
| Data | EF6, `CreateDatabaseIfNotExists` | EF Core 10 (SqlServer), migrations (`InitialCreate`) |
| CRUD | GenericServices 1.0.9 (`IListService`, `ICreateService`, ...) | EfCore.GenericServices 10.0.0 (`ICrudServices`, `ICrudServicesAsync`) |
| Mapping | AutoMapper (old) | AutoMapper **14.0.0** (pinned) |
| DI | Autofac modules + `DiModelBinder` | built-in `IServiceCollection` + `[FromServices]` |
| Logging | log4net | `Microsoft.Extensions.Logging` |
| Tests | NUnit 2.6.3 (54 tests) | NUnit 4, current Moq, `dotnet test` |

## 2. Projects
DataLayer, BizLayer, ServiceLayer, SampleWebApp, Tests. BizLayer is not in `SampleWebApp.sln` on master; add it.

## 3. Files using System.Web / MVC5-only APIs (from grep)
- `SampleWebApp/Global.asax(.cs)`, `App_Start/{RouteConfig,FilterConfig,BundleConfig}.cs` → delete, replaced by `Program.cs`.
- `SampleWebApp/Infrastructure/{DiModelBinder,WebUiInitialise,JsonNetResult}.cs` → delete (built-in DI / `JsonResult`).
- `SampleWebApp/Infrastructure/ValidationHelper.cs` → port to Core `ModelStateDictionary` + `IStatusGeneric` (see §11).
- All controllers (`System.Web.Mvc`, `MvcHtmlString` in Posts/Tags delete paths) → `Microsoft.AspNetCore.Mvc`, `HtmlString`.
- `Views/Shared/Error.cshtml`, `Views/Posts/CodeView.cshtml` (`System.Web` helpers), `Views/Web.config` → `_ViewImports.cshtml` + tag helpers.
- `Tests/Helpers/{JsonHelper,ModelStateTester}.cs` → Core `JsonResult` / `ModelStateDictionary`.
- Identity, OWIN and SignalR are referenced but unused → remove.

## 4. Legacy baseline (verified on Windows, master; not re-run)
Builds with 0 errors; NUnit 2.6.3 54/54; all UI flows pass; DB starts empty and `/Posts/Reset` seeds 4 blogs / 17 posts / 8 tags (2 of the XML's 10 tags are unreferenced, expected). No Blog Details page exists. Post Create's Bloggers/Tags labels have a pre-existing a11y warning.

## 5. Local environment
SQL Server 2022 in Docker:
`docker start mssql 2>/dev/null || docker run -d --name mssql -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD="$SA_PASSWORD" -e MSSQL_PID=Developer -p 127.0.0.1:1433:1433 mcr.microsoft.com/mssql/server:2022-latest`
The `sa` password lives only in `SampleWebApp/appsettings.Development.json` (export it as `SA_PASSWORD` before starting the container, which listens on localhost only); `appsettings.json` ships an empty connection string. Override with `ConnectionStrings__SampleWebAppDb`.

## 6. Run / build / test
- `dotnet build` (0 errors; NU1903 from AutoMapper 14 accepted)
- `dotnet test` (uses its own DB, see §11.6)
- `ASPNETCORE_ENVIRONMENT=Development dotnet run --project SampleWebApp --urls http://localhost:5000`

## 7. Database
- EF Core migrations in `DataLayer/Migrations` (`InitialCreate`); tool manifest `.config/dotnet-tools.json` (`dotnet-ef`).
- An EF6-created database cannot be upgraded by `InitialCreate` (EF6 `TagPosts` join table, no `__EFMigrationsHistory`). Use a new database.

## 8. Known web-port gotchas
- `@Html.Label("Tags", htmlAttributes: ...)` doesn't compile in Core.
- `EditorFor(m => m.Title)` emits no `data-val-*` because of the `ViewBag.Title` collision → use `<input asp-for="Title">`.
- Core's validation visitor reads computed getters: `TagNames => Tags.Select(...)` 500s on POST → `(Tags ?? []).Select(...)`.
- A failed `CreateAndSave`/`UpdateAndSave` leaves the entity tracked → `ChangeTracker.Clear()` before re-reading in the same scope.
- Success messages now use EfCore.GenericServices wording (expected difference).
- AutoMapper 15/16 throw `MethodAccessException` inside EfCore.GenericServices → pin 14.0.0.
- Namespaces: `GenericServices.Configuration` (GenericServicesConfig), `GenericServices.Setup` (GenericServicesSimpleSetup), `StatusGeneric` (IStatusGeneric).

## 9. Review items pre-empted
- `ResetBlogs` runs inside `db.Database.CreateExecutionStrategy().Execute(() => { using var tx = db.Database.BeginTransaction(); ... tx.Commit(); })`.
- `UseExceptionHandler` + `UseHsts` + `UseHttpsRedirection` outside Development.
- Tests use their own connection string/database (§11.6).
- §7 EF6-database note.

## 10. Work split
- A — DataLayer, BizLayer, ServiceLayer (owns `DataLayer/Migrations/InitialCreate`).
- B — SampleWebApp.
- C — Tests.

## 11. BINDING cross-subsession API contract
Deviations must be minimal and listed in the PR description.

### 11.1 DataLayer (namespace `DataLayer.DataClasses`, `DataLayer.DataClasses.Concrete`, `DataLayer.Startup`)
- Entities keep names and properties: `Blog {BlogId, Name, EmailAddress, Posts}`, `Post : TrackUpdate, IValidatableObject {PostId, Title, Content, BlogId, Blogger, Tags}`, `Tag {TagId, Slug, Name, Posts}`; Post↔Tag many-to-many via skip navigations. Data annotations and `Post.Validate` rules unchanged.
- `public class SampleWebAppDb : DbContext` with `public SampleWebAppDb(DbContextOptions<SampleWebAppDb> options)`, `DbSet<Blog> Blogs`, `DbSet<Post> Posts`, `DbSet<Tag> Tags`. `SaveChanges`/`SaveChangesAsync` call `TrackUpdate.UpdateTrackingInfo()` on added/modified entities.
- Tag slug uniqueness: unique index on `Tag.Slug` plus a check in SaveChanges; through `ICrudServices` a duplicate slug yields `IsValid == false` with error `"The Slug on tag '<Name>' must be unique and is already being used."` on member `Slug` (no exception reaches controllers).
- `public enum TestDataSelection { Small = 0, Medium = 1 }`
- `public static class DataLayerInitialise`:
  - `void InitialiseThis(IServiceProvider services, bool canCreateDatabase)` — when `canCreateDatabase`, applies migrations (`Database.Migrate()`); seeds nothing (legacy DB starts empty).
  - `void ResetBlogs(SampleWebAppDb db, TestDataSelection selection)` — transactional (§9); Medium = 4 blogs / 17 posts / 8 used tags.

### 11.2 ServiceLayer (namespace `ServiceLayer.Startup`)
- `public static IServiceCollection AddServiceLayer(this IServiceCollection services, string connectionString, bool isAzure)` — registers `SampleWebAppDb` (SqlServer; `EnableRetryOnFailure` when `isAzure`), EfCore.GenericServices (`ICrudServices`, `ICrudServicesAsync`) scanning the ServiceLayer DTO assembly, and the post services below.
- `public static class ServiceLayerInitialise { void InitialiseThis(IServiceProvider services, bool canCreateDatabase); }` — delegates to `DataLayerInitialise.InitialiseThis`.

### 11.3 DTOs (namespaces unchanged: `ServiceLayer.BlogServices`, `ServiceLayer.TagServices`, `ServiceLayer.PostServices`, `ServiceLayer.UiClasses`)
- `BlogListDto : ILinkToEntity<Blog> {BlogId, Name, EmailAddress, PostsCount}`
- `TagListDto : ILinkToEntity<Tag> {TagId, Name, Slug, PostsCount}`
- `SimplePostDto` / `SimplePostDtoAsync : ILinkToEntity<Post>` — same public properties as legacy (list/detail/delete views).
- `DetailPostDto` / `DetailPostDtoAsync` — same public properties as legacy (`PostId, Title, Content, BloggerName, LastUpdated, BlogId, Tags, Bloggers, UserChosenTags, LastUpdatedUtc, TagNames`); `TagNames` null-safe.
- `DropDownListType`, `MultiSelectListType` unchanged.
- Blogs and Tags CRUD: controllers use `ICrudServices`/`ICrudServicesAsync` directly with the `Blog`/`Tag` entities and the list DTOs.

### 11.4 Post create/edit services (namespace `ServiceLayer.PostServices`)
```csharp
public interface IDetailPostService {
    DetailPostDto GetNew();                       // Bloggers + UserChosenTags populated
    DetailPostDto GetForEdit(int postId);         // null if not found
    DetailPostDto ResetDto(DetailPostDto dto);    // repopulate lists after a failed POST
    IStatusGeneric Create(DetailPostDto dto);
    IStatusGeneric Update(DetailPostDto dto);
}
public interface IDetailPostServiceAsync {
    Task<DetailPostDtoAsync> GetNewAsync();
    Task<DetailPostDtoAsync> GetForEditAsync(int postId);
    Task<DetailPostDtoAsync> ResetDtoAsync(DetailPostDtoAsync dto);
    Task<IStatusGeneric> CreateAsync(DetailPostDtoAsync dto);
    Task<IStatusGeneric> UpdateAsync(DetailPostDtoAsync dto);
}
```
Errors keep legacy messages and member names (`Bloggers`, `UserChosenTags`, `Title`, top-level for content rules). `IStatusGeneric.Message` carries the success message.

### 11.5 SampleWebApp `ValidationHelper` (namespace `SampleWebApp.Infrastructure`, owned by B, tested by C)
```csharp
public static void CopyErrorsToModelState<T>(this IStatusGeneric status, ModelStateDictionary modelState, T displayDto);
public static void CopyErrorsToModelState(this IStatusGeneric status, ModelStateDictionary modelState);
public static JsonResult ReturnModelErrorsAsJson(this ModelStateDictionary modelState);   // { errorsDict = { key: { errors = [...] } } }
public static JsonResult ReturnErrorsAsJson<T>(this IStatusGeneric status, T displayDto);
```
`Program` exposes `public partial class Program {}`.

### 11.6 Tests
- Read connection string `ConnectionStrings__SampleWebAppDbTest` (env var); fallback is the local dev container with database `SampleWebAppDb-Test`. Never use `ConnectionStrings__SampleWebAppDb` (Reset would wipe the app DB).
- Tests build the DI container via `AddServiceLayer(cs, false)`.

## 12. Gotchas found during the migration
- [A] `ResetBlogs` uses `ExecuteDelete`, so identity values are not reseeded: post/tag/blog ids keep growing after every reset. Tests and curl scripts must read ids from the list pages, never hard-code `/Posts/Edit/1`.
- [A] `CrudServices` is itself the status object and is scoped: after a failed call, later calls in the same scope keep the old errors (`IsValid == false`). Use a new scope (new request) per operation in tests.
- [A] The blogger dropdown's placeholder `<option>` has no value, so browsers post its text (`--- choose blogger ---`). A curl POST that omits `Bloggers.SelectedValue` fails `[Required]` under the key `Bloggers.SelectedValue`, which the view does not render; post the placeholder text to see the legacy "blogger was not selected" error.
- [A] Duplicate slugs throw `ValidationException` from `SaveChanges`; `AddServiceLayer` maps it to an invalid status via `GenericServicesConfig.SaveChangesExceptionHandler`, and the post services catch it themselves.
- [A] With `MultipleActiveResultSets=True`, EF logs "Savepoints are disabled because of MARS" on the `SaveChanges` inside the `ResetBlogs` transaction. It is harmless because the whole reset is one transaction that is rolled back on failure.
- [A] `dotnet ef` uses `SampleWebAppDbDesignTimeFactory`, which falls back to the legacy LocalDB connection. Against the Docker SQL Server, set `ConnectionStrings__SampleWebAppDb` (with the sa login) before `dotnet tool run dotnet-ef database update --project DataLayer`.
- [A] The Tag slug regex is `\w*`, so slugs with hyphens (e.g. `new-tag`) fail validation. This is legacy behaviour.
- [B] Outside Development the app fails fast at startup if `ConnectionStrings:SampleWebAppDb` is empty (it is empty in `appsettings.json`). Set `ConnectionStrings__SampleWebAppDb` in the environment; a `WebApplicationFactory<Program>` test must set it as an environment variable, because `Program` reads it before `Build()`.
- [B] The legacy `HostTypeString` setting (Properties/Settings.settings) is now the `HostType` key in `appsettings.json` (`LocalHost`, `WebWiz`, `Azure`); `Azure` turns on `EnableRetryOnFailure`, `WebWiz` stops the database being created.
- [B] `@Html.Partial(...)` and `@Scripts.Render`/`@Styles.Render` do not exist in Core: views use `<partial name="..."/>` and plain `<script>`/`<link>` tags listing the files the old bundles held. Static file paths are case-sensitive on Linux (`Site.css`, not `site.css`).
- [B] Details/Edit with an unknown id now return 404; the legacy app rendered a view with a null model.
- Tests (C): `SaveChangesWithValidation()` without a config rethrows the `ValidationException` from the Tag slug check; pass `IWrappedConfigAndMapper.Config` (registered by `AddServiceLayer`) to get the error as an `IStatusGeneric`.
- Tests (C): EF Core has no lazy loading here, so `Post.Blogger` is null unless `.Include(x => x.Blogger)` is used; legacy EF6 tests relied on the virtual navigation.
- Tests (C): `db.Tags.Take(2)` without `OrderBy` is not stable between two queries on SQL Server; order before `Take`.
- Tests (C): ASP.NET Core `ModelStateDictionary` enumerates keys in ordinal order (`MyInt` before `MyString`), not insertion order, so `ReturnModelErrorsAsJson` key order differs from MVC 5.
- Tests (C): `System.ComponentModel.DataAnnotations.Validator` stops at a failing `[Required]`; to reproduce MVC's full per-attribute errors use `IObjectModelValidator` from `AddMvcCore().AddDataAnnotations()`.
- Tests (C): the test fallback connection is built from `SampleWebApp/appsettings.Development.json` with `Initial Catalog = SampleWebAppDb-Test`, so no credentials are duplicated in the test project.
- Tests (C): `SaveChangesWithValidation` runs `DetectChanges` and then disables auto-detect before `SaveChanges`, so `TrackUpdate.LastUpdated` set in the `SaveChanges` override was never written; `HandleChangeTracking` now calls `ChangeTracker.DetectChanges()` itself.
- Tests (C): `TestDb` refuses a `ConnectionStrings__SampleWebAppDbTest` whose database name lacks "Test", because the tests reset that database's data.

## 13. Evidence
- `dotnet build`: 0 errors (AutoMapper NU1903 warnings only). `dotnet test`: 61/61.
- curl on a fresh DB: all pages 200; `/Posts/Reset` seeds 4 blogs / 17 posts / 8 tags.
- Browser E2E (recorded, see PR #114 comment) on a fresh `SampleWebAppDb`: lists render; Reset counts; post create (incl. missing-blogger error), edit, delete; duplicate tag slug shows an inline error (no 500); unique tag create/delete; TagsAsync create/edit; edit persisted across an app restart.
