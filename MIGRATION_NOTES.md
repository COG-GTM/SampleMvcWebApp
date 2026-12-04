# SampleMvcWebApp → ASP.NET Core MVC / .NET 10 migration notes (CHAR-113)

Integration branch: `devin/1796409667-char-113-net10-replatform`. Child branches merge into it; the integration PR targets `master`.

## 1. Target stack
| | Legacy (`master`) | Target |
|---|---|---|
| Runtime | .NET Framework 4.5.1 | net10.0 |
| Web | ASP.NET MVC 5, Global.asax, Web.config, bundling | ASP.NET Core MVC, `Program.cs` minimal hosting, `appsettings*.json`, `wwwroot` |
| Data | EF6 (`CreateDatabaseIfNotExists`) | EF Core 10 SQL Server, `InitialCreate` migration applied at startup |
| Services | GenericServices 1.0.9 | EfCore.GenericServices 10.0.0 (`ICrudServices`, `ICrudServicesAsync`) + AutoMapper **14.0.0** (pinned) |
| DI | Autofac + `DiModelBinder` action-parameter injection | built-in `IServiceCollection`, `[FromServices]` |
| Logging | log4net / Trace via GenericLibsBase | `Microsoft.Extensions.Logging` |
| Tests | NUnit 2.6.3, 54 tests | NUnit 4, current Moq / Microsoft.NET.Test.Sdk |

## 2. Legacy baseline (known, do not re-derive)
Builds with 0 errors on Windows; NUnit 2.6.3 54/54; DB starts empty and `/Posts/Reset` seeds 4 blogs / 17 posts / 8 tags (2 of the XML's 10 tags are unreferenced, expected). No Blog Details page exists.

## 3. Legacy files to remove
`SampleWebApp/Global.asax(.cs)`, `App_Start/*`, `Web.config`, `Web.*.config`, `Views/Web.config`, `Log4Net.xml`, `Project_Readme.html`, `Properties/*` (AssemblyInfo, Settings), `Infrastructure/AutofacDi.cs`, `DiModelBinder.cs`, `Log4NetGenericLogger.cs`, `TraceGenericLogger.cs`, `JsonNetResult.cs`, `WebUiInitialise.cs`; every `packages.config` and `App.config`; every `Properties/AssemblyInfo.cs`; `DataLayer/Startup/DataLayerModule.cs`, `ServiceLayer/Startup/ServiceLayerModule.cs`, `BizLayer/Startup/BizLayerModule.cs`, `DataLayer/DataClasses/EfConfiguration.cs`; root `packages/`, `.vs/`. `Scripts/jquery.signalR-*.js` (SignalR is referenced but unused), `_references.js`, `*-vsdoc.js`, `*.intellisense.js`.

## 4. Files with System.Web / MVC 5 hosting usage
Controllers/*.cs, App_Start/*, Global.asax.cs, Infrastructure/{ValidationHelper,DiModelBinder,WebUiInitialise,JsonNetResult}.cs, Views/Shared/Error.cshtml, Views/Posts/CodeView.cshtml, Tests/Helpers/{JsonHelper,ModelStateTester}.cs.

## 5. Gotchas (verified on earlier ports)
- AutoMapper 15/16 throw `MethodAccessException` inside EfCore.GenericServices 10 → pin 14.0.0; NU1903 warning accepted.
- Namespaces: `GenericServices.Configuration` (GenericServicesConfig), `GenericServices.Setup` (GenericServicesSimpleSetup), `StatusGeneric` (IStatusGeneric).
- `@Html.Label("Tags", htmlAttributes: ...)` won't compile in Core.
- `EditorFor(m => m.Title)` emits no `data-val-*` because of the `ViewBag.Title` collision → use `<input asp-for="Title">`.
- Core's validation visitor reads computed getters: `TagNames => Tags.Select(...)` 500s on POST → `(Tags ?? []).Select(...)`.
- A failed `CreateAndSave`/`UpdateAndSave` leaves the entity tracked → `ChangeTracker.Clear()` before re-rendering.
- Success messages use EfCore.GenericServices wording (expected difference).
- An EF6-created database (`TagPosts` join table, no `__EFMigrationsHistory`) cannot be upgraded by `InitialCreate` → use a new database.
- `ResetBlogs` must run inside `CreateExecutionStrategy().Execute(() => { using var tx = BeginTransaction(); ... })`.
- Do not `pkill -f SampleWebApp` (it kills your own shell); kill the run shell by id.
- EF Core packages are pinned to 10.0.15 (not 10.0.0): `Microsoft.EntityFrameworkCore.Design` 10.0.0 pulls `System.Security.Cryptography.Xml` 9.0.0 / `.Pkcs` 9.0.4 (NU1903). Do not reference EF Core 10.0.0 directly in another project (NU1605 downgrade).
- EfCore.GenericServices validates through a `ValidationContext` whose service provider answers `typeof(DbContext)`, so `Tag : IValidatableObject` is where the slug-uniqueness check lives; `SaveChangesWithChecking` uses the same `Validate` path (`InitializeServiceProvider`).
- `IStatusGeneric.Errors[i].ToString()` / `GetAllErrors()` prefix the entity header (`Tag: The Slug ...`); use `ErrorResult.ErrorMessage` / `ErrorResult.MemberNames` for UI and assertions.
- EF Core 7+ keeps temporary keys out of the CLR property, so an Added `Tag` has `TagId == 0` during validation (the "exclude itself" slug check is still correct).
- The many-to-many join table is EF Core's default `PostTag` (`PostsPostId`, `TagsTagId`), not EF6's `TagPosts`.
- `_Layout.cshtml` read `WebUiInitialise.HostType`; with the infrastructure gone the footer uses `@inject IWebHostEnvironment` → `EnvironmentName`.
- `Scripts/ActionRunnerComms.js`/`ActionRunnerUi.js` depend on SignalR and were never bundled → deleted with the SignalR scripts.
- `Html.BeginForm` + explicit `Html.AntiForgeryToken()` is safe in Core (no duplicate token); keep them as-is.
- Tag slugs are alphanumeric only (`new-tag` fails `RegularExpression`), so curl tests need slugs like `newtag`; Delete and Reset actions are GETs that redirect (302) as in legacy.
- There is no `/Blogs/CodeView` in the baseline; 404 there is expected.
- `GenericServicesSimpleSetup` registers `ICrudServices` as the non-generic `GenericServices.PublicButHidden.CrudServices` (not `CrudServices<SampleWebAppDb>`); assert via `service.Context`.
- Core `ModelStateDictionary` enumerates keys in ordinal-sorted order, not insertion order, so `ReturnModelErrorsAsJson` emits `MyInt` before `MyString` (MVC 5 kept insertion order).
- `System.Text.Json` escapes `'` as `\u0027` (same as MVC 5 `Json.Encode`), so legacy JSON assertions still match.
- NUnit 4: classic asserts live in `NUnit.Framework.Legacy.ClassicAssert`; a global `using NUnit.Framework` makes `[Range]` ambiguous with DataAnnotations.
- Built-in DI throws `InvalidOperationException` ("A suitable constructor for type ...") for private ctors, where Autofac threw `DependencyResolutionException`.
- `WebApplicationFactory<Program>` runs `ServiceLayerInitialise` at startup: override `ConnectionStrings:SampleWebAppDb` with `UseSetting` or tests hit the app DB.
- EF Core `First()`/`Take()` without `OrderBy` are non-deterministic on SQL Server; legacy tests that relied on insertion order need an explicit `OrderBy`.
- `SampleWebApp/Program.cs` had a duplicate `#endregion` (CS1028) after the subB merge.

## 6. Environment
SQL Server 2022: `docker start mssql 2>/dev/null || docker run -d --name mssql -e ACCEPT_EULA=Y -e 'MSSQL_SA_PASSWORD=<dev password>' -e MSSQL_PID=Developer -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest`. The dev password lives only in `SampleWebApp/appsettings.Development.json` and `Tests/appsettings.Test.json` (local container only); `appsettings.json` ships an empty connection string. Overrides: `ConnectionStrings__SampleWebAppDb` (app), `ConnectionStrings__SampleWebAppDbTest` (tests).

## 11. BINDING cross-subsession API contract
Children implement exactly this surface. Deviations must be minimal and listed in the child PR description.

### DataLayer (net10.0, `Microsoft.EntityFrameworkCore.SqlServer` + `.Design` 10.x, `EfCore.GenericServices` not referenced here)
- Entities keep their namespaces, properties and DataAnnotations: `Blog`, `Post : TrackUpdate, IValidatableObject`, `Tag`, `TrackUpdate` (`LastUpdated { get; protected set; }`, `internal void UpdateTrackingInfo()`). `Post.Tags`/`Tag.Posts` are an EF Core skip-navigation many-to-many (`ICollection<>`).
- `DataLayer.DataClasses.SampleWebAppDb : DbContext`
  - `public SampleWebAppDb(DbContextOptions<SampleWebAppDb> options)`
  - `DbSet<Blog> Blogs`, `DbSet<Post> Posts`, `DbSet<Tag> Tags`
  - `SaveChanges()` / `SaveChangesAsync(...)` overrides call `TrackUpdate.UpdateTrackingInfo()` for every Added/Modified `TrackUpdate` entity (fix the legacy early `return` bug: use `continue` semantics).
  - Unique index on `Tag.Slug`.
  - `public IStatusGeneric SaveChangesWithChecking()` and `public Task<IStatusGeneric> SaveChangesWithCheckingAsync()` — run DataAnnotations + `IValidatableObject` validation on Added/Modified entities and the slug-uniqueness check; on failure return errors (no exception, nothing saved). Duplicate slug error: message `The Slug on tag '{Name}' must be unique and is already being used.`, member name `Slug`.
  - Slug uniqueness must also be enforced when saving through EfCore.GenericServices (`CreateAndSave`/`UpdateAndSave` on `Tag`) with the same message and member name — e.g. `Tag : IValidatableObject` reading the `DbContext` from `ValidationContext.GetService(typeof(DbContext))` with `DirectAccessValidateOnSave = true`, or equivalent.
- `DataLayer.Startup.TestDataSelection { Small = 0, Medium = 1 }`
- `DataLayer.Startup.DataLayerInitialise`
  - `public static void InitialiseThis(SampleWebAppDb context, bool canCreateDatabase)` — `canCreateDatabase` true → `context.Database.Migrate()`; then if `!context.Blogs.Any() && !context.Tags.Any()` → `ResetBlogs(context, TestDataSelection.Medium)` (seeding on Blogs alone wiped user tags after all blogs were deleted).
  - `public static void ResetBlogs(SampleWebAppDb context, TestDataSelection selection)` — transactional (execution strategy + transaction), deletes posts/tags/blogs, loads the embedded XML (`BlogsContentSimple.xml` / `BlogsContextMedium.xml`, still `EmbeddedResource`) via `LoadDbDataFromXml`, saves with `SaveChangesWithChecking`, throws `FormatException` on validation failure.
- `DataLayer.Startup.DataLayerSetup.AddDataLayer(this IServiceCollection services, string connectionString, bool isAzure = false)` — scoped `SampleWebAppDb` via `UseSqlServer(cs, o => { if (isAzure) o.EnableRetryOnFailure(); })`.
- Migration: `DataLayer/Migrations/<ts>_InitialCreate.cs` created with `dotnet tool run dotnet-ef migrations add InitialCreate --project DataLayer --output-dir Migrations`; tool manifest `.config/dotnet-tools.json` (dotnet-ef 10.x). Provide an `IDesignTimeDbContextFactory<SampleWebAppDb>` reading `ConnectionStrings__SampleWebAppDb` (fallback: a harmless localhost string without credentials).

### BizLayer (net10.0)
- Keep `BizLayer.Startup.BizLayerInitialise` as an empty-but-compiling initialiser; drop Autofac module. Add to the solution.

### ServiceLayer (net10.0, `EfCore.GenericServices` 10.0.0, `AutoMapper` 14.0.0)
- DTOs keep names, namespaces and display properties, become EfCore.GenericServices DTOs (`ILinkToEntity<T>`):
  - `BlogServices.BlogListDto` (BlogId, Name, EmailAddress, PostsCount)
  - `TagServices.TagListDto` (TagId, Name, Slug, PostsCount)
  - `PostServices.SimplePostDto` / `SimplePostDtoAsync` (PostId, BlogId, BloggerName, Title, Tags, LastUpdated, LastUpdatedUtc, TagNames)
  - `PostServices.DetailPostDto` / `DetailPostDtoAsync` (PostId, Title, Content, BloggerName, LastUpdated, LastUpdatedUtc, BlogId, Tags, TagNames, `DropDownListType Bloggers`, `MultiSelectListType UserChosenTags`). Computed getters must be null-safe.
- `UiClasses.DropDownListType`, `UiClasses.MultiSelectListType` keep their public API.
- Post create/edit needs the blogger drop-down and tag multi-select, which EfCore.GenericServices does not set up, so:
  - `PostServices.IDetailPostService` (sync, `DetailPostDto`): `DetailPostDto GetNew()`, `DetailPostDto GetForEdit(int postId)` (null if missing), `DetailPostDto ResetDto(DetailPostDto dto)` (re-populate lists keeping the user's selections), `IStatusGeneric Create(DetailPostDto dto)`, `IStatusGeneric Update(DetailPostDto dto)`.
  - `PostServices.IDetailPostServiceAsync` (async, `DetailPostDtoAsync`): `Task<DetailPostDtoAsync> GetNewAsync()`, `Task<DetailPostDtoAsync> GetForEditAsync(int postId)`, `Task<DetailPostDtoAsync> ResetDtoAsync(DetailPostDtoAsync dto)`, `Task<IStatusGeneric> CreateAsync(DetailPostDtoAsync dto)`, `Task<IStatusGeneric> UpdateAsync(DetailPostDtoAsync dto)`.
  - Validation errors keep legacy wording and member names: `Bloggers` → "The blogger was not selected. You must do that before the post can be saved." / "Could not find the blogger you selected. Did another user delete it?"; `UserChosenTags` → "You must select at least one tag for the post." / "Could not find one of the tags. Did another user delete it?"; plus the `Post.Validate` rules (Title `!`/`?`, Content sheep/lamb/cow/calf). Success messages: "Successfully created a Post" / "Successfully updated the Post".
- Everything else (lists, details, Blog/Tag create/update/delete, Post delete) goes through `ICrudServices` / `ICrudServicesAsync`.
- `ServiceLayer.Startup.ServiceLayerSetup.AddServiceLayer(this IServiceCollection services, string connectionString, bool isAzure = false)` — calls `AddDataLayer`, `GenericServicesSimpleSetup<SampleWebAppDb>(new GenericServicesConfig { DirectAccessValidateOnSave = true, DtoAccessValidateOnSave = true }, typeof(BlogListDto).Assembly)`, registers `IDetailPostService`, `IDetailPostServiceAsync` (scoped).
- `ServiceLayer.Startup.ServiceLayerInitialise.InitialiseThis(IServiceProvider services, bool canCreateDatabase)` — creates a scope, resolves `SampleWebAppDb`, calls `DataLayerInitialise.InitialiseThis`.

### SampleWebApp (Microsoft.NET.Sdk.Web, net10.0)
- `Program.cs`: `AddControllersWithViews()`, `AddServiceLayer(builder.Configuration.GetConnectionString("SampleWebAppDb"), isAzure: false)`, `ServiceLayerInitialise.InitialiseThis(app.Services, canCreateDatabase: true)`, `UseExceptionHandler("/Home/Error")` + `UseHsts()` + `UseHttpsRedirection()` outside Development, `UseStaticFiles()`, default route `{controller=Home}/{action=Index}/{id?}`, `public partial class Program {}`.
- `SampleWebApp.Infrastructure.ValidationHelper` (Tests depend on these exact signatures):
  - `void CopyErrorsToModelState<T>(this IStatusGeneric status, ModelStateDictionary modelState, T displayDto)` — errors whose member name is a public property of `displayDto` go on that key, others on `""`.
  - `void CopyErrorsToModelState(this IStatusGeneric status, ModelStateDictionary modelState)` — all on `""`.
  - `JsonResult ReturnModelErrorsAsJson(this ModelStateDictionary modelState)` — throws `ArgumentException` if valid; `Value` = `new { errorsDict = Dictionary<string, object> }` where each value is `new { errors = IEnumerable<string> }`.
  - `JsonResult ReturnErrorsAsJson<T>(this IStatusGeneric status, T displayDto)` — throws `ArgumentException` if valid.
- Routes/URLs and view names are unchanged (`/Blogs`, `/Posts`, `/PostsAsync`, `/Tags`, `/TagsAsync`, `/Posts/Reset`, `/PostsAsync/Reset`, `/Posts/NumPosts`, `/Posts/Delay`, `/Home/{Index,About,Contact,Internals,CodeView}`, `*/CodeView`). TempData keys `message` / `errorMessage` unchanged. Unknown ids return 404.

### Tests (net10.0, NUnit 4)
- Read `ConnectionStrings__SampleWebAppDbTest` (env) or `Tests/appsettings.Test.json`; database name `SampleWebAppDb-Test`. Never the app's database.
- Port all legacy tests; replace Autofac DI tests with equivalent `ServiceCollection` tests; replace `System.Web.Mvc` helpers with ASP.NET Core `ModelStateDictionary` / `JsonResult`.
