# OpenAkeneo.RestApiClient

> Unofficial .NET client (net8.0/net9.0) for the Akeneo PIM REST API, v{VERSION}. One
> resource-oriented entry point — `AkeneoClient` — covering every operation in the Akeneo REST
> API specification: products, models, attributes, families, categories, channels, reference
> entities, assets, catalogs, workflows, rules, jobs, bulk upserts, and media. This file is the
> entry point for AI assistants: read it first, then follow the per-resource links at the
> bottom for exact signatures.

NuGet: `dotnet add package OpenAkeneo.RestApiClient` · Source: https://github.com/OpenAkeneo/dotnet-rest-api-client
This file and the per-resource pages also ship inside the NuGet package
(`~/.nuget/packages/openakeneo.restapiclient/<version>/llms.txt` and `docs/`).

**Migrating from 0.9?** The flat `AkeneoContext` methods still work — they are not
`[Obsolete]`, but they are frozen — and now delegate into the facade. The complete flat→facade map is in
[migration.md](https://raw.githubusercontent.com/OpenAkeneo/dotnet-rest-api-client/main/docs/api/migration.md);
`context.Client` exposes the facade on an existing context so call sites can migrate one by one.

## Setup

```csharp
// Dependency injection (recommended — shares one OAuth token across resolutions):
services.AddAkeneoClient(new AkeneoRestApiSettings
{
    ClientId = "...", ClientSecret = "...",
    Username = "...", Password = "...",
    RestApiUrl = "https://my-tenant.cloud.akeneo.com"
});
// then inject AkeneoClient. Named connections: services.AddAkeneoClient("tenant-b", settings)
// and resolve IAkeneoClientFactory to Get("tenant-b").

// Direct construction (scripts) — AkeneoClient owns the HttpClient; dispose it:
using var client = new AkeneoClient(settings);
```

Tokens, refresh, 401 retry, and rate-limit (429) back-off are fully automatic. You never handle
OAuth yourself.

## Core patterns — read these before picking a method

1. **Address entities through handles, then call a verb.** `client.Products[uuid]`,
   `client.Products.BySku("sku")`, `client.Attributes["color"]`, nested:
   `client.Attributes["color"].Options["red"]`, `client.Families["shoes"].Variants[...]`,
   `client.ReferenceEntities["brand"].Records["nike"]`. Handles are cheap structs; building one
   performs no I/O.
2. **The verb grammar is uniform.** `GetAsync()` (throws on 404) · `GetOrDefaultAsync()`
   (**null** on 404 — the existence check) · `ListAsync(query)` (one `Page<T>`) ·
   `StreamAsync(query)` (lazy `IAsyncEnumerable<T>` across all pages — prefer this) ·
   `UpsertAsync(entity)` (PATCH-merge: creates or merges, then returns the refreshed entity —
   the default write) · `UpsertManyAsync(entities)` (bulk) · `CreateAsync(entity)` (plain POST,
   422 if it exists) · `DeleteAsync()`.
3. **Pages continue themselves.** `Page<T>` is the page items plus `HasNext` /
   `GetNextAsync()`; `TotalCount` is populated only when the query sets `WithCount = true`.
   For "give me everything" use `StreamAsync(...)` or `.ToListAsync()` on it.
4. **Product streams scale past 10 000 items; manual paging does not.**
   `client.Products.StreamAsync(...)` and `Products.Models.StreamAsync(...)` use
   `search_after` cursors internally. Page-number listings hard-cap at 10 000 items (Akeneo 422).
5. **Bulk beats loops.** `UpsertManyAsync(IEnumerable<T>)` on the resource sends one HTTP call
   per 100 items and returns `BulkResult`: check `AllSucceeded`, iterate `Failures` (per-item
   `StatusCode` 201 created / 204 updated / 422 rejected with `Message`) — **a bulk call does
   not throw for individual rejections**.
6. **Write values with builders, read them with `TryAs*`.**
   `product.SetValue("weight", Value.Metric(12.5m, "KILOGRAM"), locale: null, scope: null)`;
   `product.GetValue("weight")?.Value.TryAsMetric(out var m)`. Builders: `Value.Text/Boolean/`
   `Number/Date/Option(s)/Metric/Prices/MediaCode/Assets/Raw`. Readers: `TryAsText/Boolean/`
   `Number/Metric/Prices/Strings`, `AsString()`. Never string-parse `Data`'s runtime type.
7. **`Enabled` on products is `bool?`.** Leave it `null` to get the server default (**enabled**).
   Setting `false` explicitly disables. Never assume unset means disabled.
8. **Media uploads take a typed target.** Product media:
   `Products.MediaFiles.UploadAsync(bytes, name, mime, MediaTarget.Product("sku", "attr"))`
   (or `MediaTarget.ProductModel`); category media needs `MediaTarget.Category`. Asset and
   reference-entity uploads need no target. All uploads return the created **media-file code**;
   codes contain `/` segments (`3/b/5/a/photo.jpg` is ONE code — pass it whole).
9. **Large media: use `OpenReadAsync`.** It streams without buffering (dispose the stream);
   `DownloadAsync` buffers the whole file into `byte[]`.
10. **Probe features before using gated resources.** `await client.Capabilities.HasAsync(
    Feature.ReferenceEntities)` (cached per feature). Workflows, rules, ui-extensions,
    catalogs-for-apps, drafts return 401/403/404 on unlicensed tenants — probe or degrade.
11. **Errors are one exception type.** Everything throws `AkeneoApiException` with
    `StatusCode`, `ApiMessage`, `RequestUrl`, `ResponseBody`, and `FieldErrors` (per-field 422
    details). `GetOrDefaultAsync` is the only 404-swallowing call.
12. **Raw escape hatch.** `client.Service.HttpGetAsync/HttpPostAsync/...` for endpoints not
    covered — auth + retry included.

## Attribute value `data` shapes (instance-confirmed)

| Attribute type | `Data` shape | Builder / reader |
|---|---|---|
| `pim_catalog_text` / `textarea` / `identifier` / `date` / `simpleselect` / `image` / `file` | `string` | `Value.Text/Date/Option/MediaCode` · `TryAsText` |
| `pim_catalog_boolean` | `bool` | `Value.Boolean` · `TryAsBoolean` |
| `pim_catalog_number` | `long` / `double` | `Value.Number` · `TryAsNumber` |
| `pim_catalog_multiselect` / `asset_collection` / reference-entity collection | list of `string` | `Value.Options/Assets` · `TryAsStrings` |
| `pim_catalog_metric` | `{ amount, unit }` | `Value.Metric` · `TryAsMetric` |
| `pim_catalog_price_collection` | list of `{ amount, currency }` | `Value.Prices` · `TryAsPrices` |
| `pim_catalog_table` | list of row objects | `Value.Raw` · `Raw.GetData<T>()` |

## Which call do I use? (task → call)

| Task | Call |
|---|---|
| Read every product | `client.Products.StreamAsync()` (UUID payloads) |
| Filter products server-side | `Products.StreamAsync(new ProductQuery { Search = filterJson })`, or `Products.SearchAsync(body)` for large payloads |
| Does X exist? | `client.Xxx[code].GetOrDefaultAsync() is not null` |
| Create/update one entity | `client.Xxx.UpsertAsync(entity)` (PATCH-merge, returns refreshed entity) |
| Import many entities | `client.Xxx.UpsertManyAsync(entities)` → `BulkResult` |
| Create product, server picks UUID | `Products.CreateAsync(new ProductUuid())` — UUID resolved from the response |
| Read/write a product value | `GetValue`/`SetValue` + `Value` builders / `TryAs*` readers (pattern 6) |
| Delete | `Products[uuid].DeleteAsync()`, `Products.BySku(sku).DeleteAsync()`, `Products.Models[code].DeleteAsync()`, `AssetFamilies[f].Assets[a].DeleteAsync()`, `Catalogs[id].DeleteAsync()`, `UiExtensions[uuid].DeleteAsync()` (most other resources are not deletable via the API) |
| Put an image on a product | `Products.MediaFiles.UploadAsync(bytes, name, mime, MediaTarget.Product(sku, attr))` — uploads **and links** in one call |
| Download media | `...MediaFiles[code].DownloadAsync()` / `.OpenReadAsync()` (products); `AssetFamilies.MediaFiles.DownloadAsync(code)` (assets) |
| Variant tree | `Products.Models[code].Variants` / `.SubModels`; `Products[uuid].GetParentModelAsync()` |
| Set up catalog structure | attributes → attribute options → families → family variants (in that order; referenced codes must exist first) |
| Reference data (brands etc.) | `ReferenceEntities[code]` + `.Records`; across all entities: `ReferenceEntities.AllRecords` (eventually consistent) |
| Digital asset library | `AssetFamilies[code]` + `.Attributes`/`.Assets`; upload via `AssetFamilies.MediaFiles.UploadAsync` |
| Run an import/export job | `Jobs.Imports(code).LaunchAsync()` / `Jobs.Exports(code).LaunchAsync()` |
| Is feature X licensed? | `Capabilities.HasAsync(Feature.X)` |
| Instance metadata | `System.GetInformationAsync()`, `System.GetOverviewAsync()` |
| Raw endpoint not covered | `client.Service.HttpGetAsync/HttpPostAsync/...` (auth + retry included) |
