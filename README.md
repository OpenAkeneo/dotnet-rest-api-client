# OpenAkeneo.RestApiClient

[![NuGet](https://img.shields.io/nuget/v/OpenAkeneo.RestApiClient)](https://www.nuget.org/packages/OpenAkeneo.RestApiClient)
[![NuGet Downloads](https://img.shields.io/nuget/dt/OpenAkeneo.RestApiClient)](https://www.nuget.org/packages/OpenAkeneo.RestApiClient)
[![Build](https://github.com/OpenAkeneo/dotnet-rest-api-client/actions/workflows/ci.yml/badge.svg)](https://github.com/OpenAkeneo/dotnet-rest-api-client/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/OpenAkeneo/dotnet-rest-api-client/blob/main/LICENSE)

Unofficial .NET client library for the [Akeneo PIM](https://www.akeneo.com/) REST API — a resource-oriented client with typed models, automatic OAuth token management, streaming pagination, and Polly-based retry handling.

> Note: This project is currently in development, APIs may change between minor versions until 1.0. Use at your own risk!

> Note: Akeneo is a registered trademark of Akeneo SA. This project is not affiliated with Akeneo SA.

> Note: This project was developed with assistance from AI tools. Please consider this fact against your AI governance policy before using this library.

---

## Why this exists

Akeneo does not publish an official .NET SDK. The options available are either outdated, incomplete, or tightly coupled to specific project structures. This library was built to fill that gap — a clean, modern .NET client that handles the OAuth lifecycle, retries, and HAL pagination so you can focus on working with your PIM data rather than the HTTP layer.

---

## Features

- **Spec-complete**: every operation in the Akeneo REST API specification — products, models, attributes, families, categories, channels, reference entities, assets, catalogs, rules, workflows, UI extensions, jobs, and media
- **Resource-oriented `AkeneoClient`**: navigate by domain concept (`client.Products[uuid]`, `client.Attributes["color"].Options["red"]`, `client.Products.Models["tee"].Variants`) with a uniform verb grammar — `GetAsync` / `GetOrDefaultAsync` (null on 404) / `ListAsync` / `StreamAsync` / `UpsertAsync` / `UpsertManyAsync` / `CreateAsync` / `DeleteAsync`
- **Typed attribute values**: write with builders (`Value.Metric(12.5m, "KILOGRAM")`), read with safe accessors (`TryAsMetric`, `TryAsPrices`, …) — no hand-assembled dictionaries, no runtime-type guessing
- Automatic OAuth token acquisition, shared caching across DI resolutions, and proactive refresh at 75% of token lifetime; transparent 401 retry
- `IAsyncEnumerable<T>` streaming for all list resources — pagination handled internally by ONE paginator, including `search_after` cursors (no 10 000-item page ceiling on products); single pages self-continue via `Page<T>.GetNextAsync()`
- **Bulk upserts** on every batchable resource: 100 items per HTTP call, auto-chunked, returning a typed `BulkResult` with per-item outcomes
- **Typed media uploads**: `MediaTarget.Product/ProductModel/Category` links the file to its attribute value in one call; streaming downloads for large files
- **Feature probes**: `client.Capabilities.HasAsync(Feature.ReferenceEntities)` — cached, typed detection for Enterprise/plan-gated features
- Named multi-tenant connections via DI (`AddAkeneoClient("tenant-b", …)` + `IAkeneoClientFactory`)
- Polly resilience pipeline: 5 retries with exponential back-off, jitter, and `Retry-After` support — verb-aware, so non-idempotent POSTs are never replayed after ambiguous failures
- `CancellationToken` support on every method; optional disk-based token cache
- LLM-ready documentation (`llms.txt` + per-resource pages) generated from the compiled surface and shipped in the package

---

## AI & LLM Integration

Are you using an AI coding assistant (like GitHub Copilot, Cursor, or Claude) to help you build with `OpenAkeneo.RestApiClient`? The library ships LLM-oriented documentation following the **llms.txt** convention, generated directly from the compiled API surface so it can never drift from the code:

- **[llms.txt](https://raw.githubusercontent.com/OpenAkeneo/dotnet-rest-api-client/main/llms.txt)** — the single entry point: setup, the core patterns and gotchas, a task→call decision table, and links to per-resource reference pages.
- **[docs/api/](https://github.com/OpenAkeneo/dotnet-rest-api-client/tree/main/docs/api)** — one compact page per resource (products, asset families, workflows, …) with every type and member's exact signature, purpose, parameters, and resource-specific pitfalls — plus **[migration.md](https://github.com/OpenAkeneo/dotnet-rest-api-client/blob/main/docs/api/migration.md)** mapping every legacy `AkeneoContext` method to its `AkeneoClient` replacement.

Both are also included in the NuGet package (`llms.txt` at the package root, pages under `docs/`), so agents working offline can read them from the package cache at `~/.nuget/packages/openakeneo.restapiclient/<version>/`.

**Prompt Example:**
> "Read `https://raw.githubusercontent.com/OpenAkeneo/dotnet-rest-api-client/main/llms.txt`, pick the right calls for updating products, then follow its per-resource links for exact signatures before writing the C# code."

The per-resource pages also carry the instance-confirmed reference data an assistant needs to write
correct values: valid `Type` string literals for product/reference-entity/asset attributes, the
runtime `Data` shape per attribute type (and which builder/reader to use), valid
`ValidationRule`/`MediaType` literals, and which model fields are server-managed and must be
omitted from write payloads.

---

## Installation

```bash
dotnet add package OpenAkeneo.RestApiClient
```

Or search for `OpenAkeneo.RestApiClient` in the NuGet Package Manager.

---

## Quickstart

```csharp
// 1. Load settings
var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false)
    .Build();

var settings = configuration.GetSection("AkeneoSettings").Get<AkeneoRestApiSettings>();

// 2. Create the client (owns its HttpClient — dispose it; for services use DI, see below)
using var client = new AkeneoClient(settings);

// 3. Use it
await foreach (var product in client.Products.StreamAsync())
    Console.WriteLine($"{product.Uuid} — enabled: {product.Enabled}");

var shirt = await client.Products.BySku("shirt-001").GetOrDefaultAsync();  // null if absent
```

---

## Configuration

Copy `appsettings.example.json` to `appsettings.json` and fill in your credentials:

```json
{
  "AkeneoSettings": {
    "Id": "MyConnection",
    "Name": "My Akeneo Connection",
    "ClientId": "your_client_id",
    "ClientSecret": "your_client_secret",
    "Username": "your_api_username",
    "Password": "your_api_password",
    "RestApiUrl": "https://your-instance.cloud.akeneo.com",
    "TokenFilePath": ""
  }
}
```

`TokenFilePath` is optional. When set (e.g. `"akeneo_token.{0}.json"`), the OAuth token is cached to disk and reused across restarts. Leave empty to cache in memory only.

> **Security note:** `TokenFilePath` should point to a directory with restrictive ACLs. Never place it on a shared filesystem or in a web-accessible path.

---

## Architecture

| Layer | Type | Responsibility |
|-------|------|----------------|
| Low-level | `AkeneoRestApiService` | OAuth, HTTP, retries, token cache (escape hatch: `client.Service`) |
| High-level | `AkeneoClient` | Resource-oriented surface: `Products`, `Attributes`, `Families`, … |
| Legacy | `AkeneoContext` | The 0.9 flat surface — `[Obsolete]`, delegates into `AkeneoClient`; kept indefinitely but frozen |

For most use cases, only `AkeneoClient` is needed.

---

## Migrating from 0.9 (`AkeneoContext`)

Every flat `AkeneoContext` method still works in 0.10 but is `[Obsolete]` and now delegates into
the facade — the compiler warning on each call site names its exact replacement, and
[docs/api/migration.md](docs/api/migration.md) lists the complete map (all 229 methods). To
migrate incrementally, reach the facade from an existing context:

```csharp
var client = context.Client;   // same connection, same token — migrate call sites one by one
```

The flat surface stays available indefinitely as a thin delegation layer, but it is frozen —
new capabilities land on `AkeneoClient` only. Suppress the deprecation warnings with
`<NoWarn>$(NoWarn);CS0618</NoWarn>` if you choose to stay on it.

---

## Dependency Injection (ASP.NET Core / hosted services)

For long-running applications, use `AddAkeneoClient` so `IHttpClientFactory` manages handler rotation, preventing stale-DNS and socket exhaustion:

```csharp
// Program.cs
var settings = builder.Configuration.GetSection("AkeneoSettings").Get<AkeneoRestApiSettings>();

builder.Services.AddAkeneoClient(settings);
```

Then inject `AkeneoClient` into your services:

```csharp
public class ProductSyncService(AkeneoClient akeneo)
{
    public async Task SyncAsync(CancellationToken ct)
    {
        await foreach (var product in akeneo.Products.StreamAsync(ct: ct))
        {
            // process product
        }
    }
}
```

Multiple tenants? Register named connections and resolve them via the factory:

```csharp
builder.Services.AddAkeneoClient("production", prodSettings);
builder.Services.AddAkeneoClient("sandbox", builder.Configuration.GetSection("AkeneoSandbox"));

public class SyncJob(IAkeneoClientFactory akeneo)
{
    public async Task RunAsync(CancellationToken ct)
    {
        var sandbox = akeneo.Get("sandbox");
        // ...
    }
}
```

For scripts and console apps where DI is not used, `new AkeneoClient(settings)` is the simpler option.

---

## Usage

### Token Management

Tokens are acquired automatically on the first call. Explicit control is also available:

```csharp
var token = await client.Service.GetTokenAsync();
var freshToken = await client.Service.GetTokenAsync(forceRefresh: true);
```

Tokens are refreshed automatically at 75% of their lifetime. On a `401 Unauthorized` response the service transparently fetches a new token and retries once.

---

### Error Handling

All API errors throw `AkeneoApiException` — and for the common "does it exist?" case,
`GetOrDefaultAsync` returns `null` instead of throwing on 404:

```csharp
var product = await client.Products[uuid].GetOrDefaultAsync();
if (product is null) { /* not found */ }

try
{
    await client.Products.UpsertAsync(invalidProduct);
}
catch (AkeneoApiException ex)
{
    Console.WriteLine($"API error {ex.StatusCode} at {ex.RequestUrl}: {ex.ApiMessage}");
    foreach (var error in ex.FieldErrors ?? [])
        Console.WriteLine($"  {error.Property}: {error.Message}");
}
```

---

### Pagination Patterns

Every list resource exposes the same two access patterns:

| Call | Description |
|------|-------------|
| `StreamAsync(query)` | `IAsyncEnumerable<T>` — yields items one-by-one, fetches pages on demand. Best for large catalogs; products use `search_after` internally (no 10k ceiling). |
| `ListAsync(query)` | One `Page<T>` (an `IReadOnlyList<T>`): continue with `page.HasNext` / `page.GetNextAsync()`; `page.TotalCount` when the query sets `WithCount = true`. |

Materialise a stream with the bundled extension: `await client.Attributes.StreamAsync().ToListAsync()`.

---

### Search Filter Syntax

List queries accept a `Search` filter — JSON following the [Akeneo filter syntax](https://api.akeneo.com/documentation/filter.html):

```csharp
// Products enabled in the ecommerce channel, two locales
var query = new ProductQuery
{
    Search = """{"enabled":[{"operator":"=","value":true}]}""",
    Scope = "ecommerce",
    Locales = ["en_US", "fr_FR"]
};
await foreach (var product in client.Products.StreamAsync(query))
    Console.WriteLine(product.Uuid);

// Attributes of a specific type
var attrQuery = new AttributeQuery
{
    Search = """{"type":[{"operator":"IN","value":["pim_catalog_simpleselect"]}]}"""
};
```

The `Search` value must be valid JSON — the library handles URL encoding automatically.

---

### Products

Two addresses for the same entities: **UUID** (modern) and **SKU/identifier** (legacy).

```csharp
// Stream all products
await foreach (var p in client.Products.StreamAsync())
    Console.WriteLine($"{p.Uuid} — enabled: {p.Enabled}");

// One product — by UUID or by SKU
var byUuid = await client.Products[Guid.Parse("a4f47e32-...")].GetAsync();
var bySku  = await client.Products.BySku("shirt-001").GetOrDefaultAsync();

// Create or update (PATCH-merge; returns the refreshed entity)
var updated = await client.Products.UpsertAsync(new ProductIdentifier
{
    Identifier = "shirt-001",
    Family = "clothing",
    Enabled = true
});

// Create with a server-generated UUID (POST; resolved from the Location header)
var created = await client.Products.CreateAsync(new ProductUuid { Family = "clothing" });

// Bulk import — one HTTP call per 100 items, typed per-item results
var result = await client.Products.UpsertManyAsync(products);
if (!result.AllSucceeded)
    foreach (var failure in result.Failures)
        Console.WriteLine($"{failure.Key}: {failure.StatusCode} {failure.Message}");

// Delete
await client.Products.BySku("shirt-001").DeleteAsync();

// Search with a POST body (filter payloads too large for a query string)
var page = await client.Products.SearchAsync("""{"search":{"enabled":[{"operator":"=","value":true}]}}""");
```

---

### Attribute Values — typed read & write

```csharp
var product = await client.Products.BySku("shirt-001").GetAsync();

// Write: builders assemble the correct wire shape (culture-invariant)
product.SetValue("name", Value.Text("Classic Tee"), locale: "en_US");
product.SetValue("weight", Value.Metric(0.2m, "KILOGRAM"));
product.SetValue("price", Value.Prices(("EUR", 29.90m), ("USD", 32.00m)));
product.SetValue("is_new", Value.Boolean(true));
await client.Products.UpsertAsync(product);

// Read: TryAs* accessors return false on shape mismatch instead of throwing
if (product.GetValue("weight") is { } weight && weight.TryAsMetric(out var metric))
    Console.WriteLine($"{metric.Amount} {metric.Unit}");

var name = product.GetString("name", locale: "en_US");
```

---

### Product Models & the Variant Tree

```csharp
await foreach (var model in client.Products.Models.StreamAsync())
    Console.WriteLine($"{model.Code} — family: {model.Family}");

var model = await client.Products.Models["summer_2024"].GetAsync();

await client.Products.Models.UpsertAsync(new ProductModel
{
    Code = "summer_2024",
    Family = "clothing",
    FamilyVariant = "clothing_color_size"
});

// Navigate the tree
await foreach (var variant in client.Products.Models["summer_2024"].Variants.StreamAsync())
    Console.WriteLine(variant.Uuid);

var parent = await client.Products[variantUuid].GetParentModelAsync(); // null for simple products
```

---

### Media Files

```csharp
// Upload AND link to a product attribute value in one call (required by the API)
var bytes = await File.ReadAllBytesAsync("image.jpg");
var code = await client.Products.MediaFiles.UploadAsync(
    bytes, "image.jpg", "image/jpeg",
    MediaTarget.Product("shirt-001", "picture"));

// Download (byte[] or unbuffered stream for large files)
var content = await client.Products.MediaFiles[code].DownloadAsync();
await using var stream = await client.Products.MediaFiles[code].OpenReadAsync();

// Asset & reference-entity media need no link target
var assetFileCode = await client.AssetFamilies.MediaFiles.UploadAsync(bytes, "photo.jpg", "image/jpeg");

// Category media (enriched categories feature)
var bannerCode = await client.Categories.MediaFiles.UploadAsync(
    bytes, "banner.png", "image/png",
    MediaTarget.Category("sale", "image_1"));
```

Media-file codes contain `/` segments (`f/f/c/f/ffcf2...jpg` is ONE code) — pass them whole.

---

### Catalog Structure

```csharp
// Attributes, options, groups
await client.Attributes.UpsertAsync(new AkeneoAttribute
{
    Code = "color", Type = "pim_catalog_simpleselect", Group = "general"
});
await client.Attributes["color"].Options.UpsertAsync(new AttributeOption
{
    Code = "navy", Labels = new() { ["en_US"] = "Navy Blue" }
});
await client.Attributes.Groups.UpsertAsync(new AttributeGroup
{
    Code = "marketing", Labels = new() { ["en_US"] = "Marketing" }
});

// Families and their variants
await client.Families.UpsertAsync(new Family
{
    Code = "clothing", AttributeAsLabel = "sku", Attributes = ["sku", "name", "color"]
});
await client.Families["clothing"].Variants.UpsertAsync(new FamilyVariant
{
    Code = "clothing_color", /* variant attribute sets */
});

// Categories (need an existing parent)
await client.Categories.UpsertAsync(new Category
{
    Code = "sale", Parent = "master", Labels = new() { ["en_US"] = "Sale" }
});

// Channels / locales / currencies / measurement families / association types
var channels = await client.Channels.ListAsync();
var locales = await client.Locales.StreamAsync().ToListAsync();
var families = await client.MeasurementFamilies.ListAsync();
await client.AssociationTypes.UpsertAsync(new AssociationType { Code = "bundle" });
```

---

### Reference Entities

```csharp
await client.ReferenceEntities.UpsertAsync(new ReferenceEntity { Code = "brand" });

await client.ReferenceEntities["brand"].Attributes.UpsertAsync(
    new ReferenceEntityAttribute { Code = "description", Type = "text" });

await client.ReferenceEntities["brand"].Records.UpsertManyAsync(records);
var record = await client.ReferenceEntities["brand"].Records["nike"].GetAsync();

// Across ALL entities (search-index backed — eventually consistent; prefer per-entity
// Records for read-after-write)
await foreach (var r in client.ReferenceEntities.AllRecords.StreamAsync(referenceEntity: "brand"))
    Console.WriteLine(r.Code);
```

---

### Asset Families

```csharp
await client.AssetFamilies.UpsertAsync(new AssetFamily { Code = "packshots" });
await client.AssetFamilies["packshots"].Attributes.UpsertAsync(
    new AssetAttribute { Code = "alt_text", Type = "text" });

await foreach (var asset in client.AssetFamilies["packshots"].Assets.StreamAsync())
    Console.WriteLine(asset.Code);

await client.AssetFamilies["packshots"].Assets["front_view"].DeleteAsync();
```

---

### Feature Probes, Jobs, Workflows, Catalogs, Rules

```csharp
// Typed feature detection (cached per client)
if (await client.Capabilities.HasAsync(Feature.Workflows))
{
    await foreach (var task in client.Workflows.Tasks.StreamAsync())
        Console.WriteLine($"{task.Uuid} — {task.Status}");
    await client.Workflows.Tasks[taskUuid].ApproveAsync();
}

// Jobs
var run = await client.Jobs.Exports("csv_product_export").LaunchAsync();
var dry = await client.Jobs.Imports("csv_product_import").LaunchAsync(isDryRun: true);

// Catalogs for Apps (app-token gated)
var catalog = await client.Catalogs.CreateAsync(new Catalog { Name = "B2B Catalog" });
await foreach (var p in client.Catalogs[catalog.Id!].Products.StreamAsync())
    Console.WriteLine(p.Uuid);

// Rules Engine (PUT-replace semantics; an Enabled rule mutates real data!)
var rule = await client.Rules["set_default_name"].GetOrDefaultAsync();
```

---

### System & Raw Access

```csharp
var info = await client.System.GetInformationAsync();
Console.WriteLine($"Akeneo {info.Edition} {info.Version}");

// Raw endpoint not covered by a typed call — auth + retry still apply
var json = await client.Service.HttpGetAsync("/api/rest/v1/some-endpoint");
```

---

### Cancellation Token Support

Every method accepts an optional `CancellationToken`:

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));

await foreach (var product in client.Products.StreamAsync(ct: cts.Token))
    Console.WriteLine(product.Uuid);
```

---

### Resilience and Retries

`AkeneoRestApiService` uses a Polly resilience pipeline aligned with [Akeneo's recommended retry strategy](https://api.akeneo.com/documentation/good-practices.html#retry-strategy):

- 5 retries with exponential back-off starting at 500 ms, capped at 30 s, with jitter
- Handles `429 Too Many Requests`, `408 Request Timeout`, transient `5xx` errors, and network faults
- Respects the `Retry-After` response header automatically
- Logs retries at `Warning` level when a logger is provided

No additional configuration is required.

---

## API Reference

Full Akeneo REST API documentation: [api.akeneo.com](https://api.akeneo.com/api-reference.html)

---

## License

[MIT](LICENSE)
