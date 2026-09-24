# Client & core types — OpenAkeneo.RestApiClient

The `AkeneoClient` facade root and the shared building blocks every resource uses.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Core notes:**
- One `AkeneoClient` per connection. DI (`AddAkeneoClient`) shares one OAuth token across all
  resolutions; named connections via `AddAkeneoClient(name, settings)` + `IAkeneoClientFactory`.
  A directly-constructed client owns its `HttpClient` — dispose it.
- The verb grammar (`GetAsync`/`GetOrDefaultAsync`/`ListAsync`/`StreamAsync`/`UpsertAsync`/
  `UpsertManyAsync`/`CreateAsync`/`DeleteAsync`) is uniform across resources — see llms.txt
  pattern 2.
- `Page<T>` implements `IReadOnlyList<T>` and continues itself (`HasNext`/`GetNextAsync`);
  `TotalCount` is populated only when the query sets `WithCount = true`.
- `UpsertManyAsync` chunks at 100 items per HTTP call; `BulkResult.Failures` carries per-item
  422 rejections (`Line` numbers are absolute across chunks). Referenced codes must exist
  before the batch runs; a missing reference rejects that line, the rest still apply.
- Value builders serialise culture-invariantly (`Value.Metric(12.5m, ...)` is `"12.5"` under
  any thread culture). `TryAs*` readers return `false` for mismatched shapes instead of
  throwing; `Raw` exposes the untyped `ProductValue` underneath.
- `MediaTarget` validates its kind at the call site: a `MediaTarget.Category` passed to a
  product upload throws `ArgumentException` before any I/O.
- The flat `AkeneoContext` remains fully supported, delegating into this facade. It is not
  `[Obsolete]` — but it is frozen: new capabilities land on `AkeneoClient` only. See
  migration.md; `context.Client` bridges an existing context to the facade.

## `AkeneoClient`

The resource-oriented Akeneo client (the 1.0 surface). Navigate by domain concept: `client.Products[uuid]`, `client.Products.Models["tshirt"].Variants`, `client.AssetFamilies["packshots"].Assets` — parent keys bind once via indexers, list endpoints take one query record, and pagination is handled uniformly by `Page` / `StreamAsync`. The flat `AkeneoContext` remains available during the 0.10.x transition and delegates into this client; new code should use `AkeneoClient` directly.

- `IAkeneoRestApiService Service` — The low-level transport (token management, retries, raw HTTP) — the escape hatch for endpoints without a typed method. Authentication and resilience apply automatically.
- `ProductsResource Products` — The product world: items (by UUID or SKU), models and the variant tree, product media files.
- `AttributesResource Attributes` — Product attributes, their options, and attribute groups (`Attributes.Groups`).
- `FamiliesResource Families` — Product families and their variants.
- `CategoriesResource Categories` — Categories and enriched-category media files.
- `ChannelsResource Channels` — Channels (sales contexts).
- `LocalesResource Locales` — Locales (read-only in the API).
- `CurrenciesResource Currencies` — Currencies (read-only in the API).
- `MeasurementFamiliesResource MeasurementFamilies` — Measurement families (batch list/upsert).
- `AssociationTypesResource AssociationTypes` — Association types.
- `ReferenceEntitiesResource ReferenceEntities` — Reference entities: attributes, options, records (per-entity and cross-entity), media files.
- `AssetFamiliesResource AssetFamilies` — Asset families: attributes, options, assets, media files.
- `CatalogsResource Catalogs` — Catalogs for Apps (feature-gated: requires an app token).
- `WorkflowsResource Workflows` — Workflows: definitions, step assignees, tasks, executions (Enterprise feature).
- `RulesResource Rules` — Rule definitions (Rules Engine, Enterprise feature).
- `JobsResource Jobs` — Import/export job launching.
- `UiExtensionsResource UiExtensions` — UI extensions.
- `DataArchitectResource DataArchitect` — Data Architect agent (modelization suggestions).
- `SystemResource System` — Instance metadata: system information, API overview, user permissions.
- `CapabilitiesResource Capabilities` — Typed feature probes (replaces catch-and-parse feature detection).
- `string ConnectionId` — Identifies this connection (mapped from the API credentials id or username).
- `string ConnectionName` — Human-readable name for this connection.
- `string ConnectionUrl` — Base REST API URL for this connection.

## `IAkeneoClientFactory`

Resolves `AkeneoClient` instances for named connections registered via `AddAkeneoClient(name, …)`. Each call returns a fresh, cheap client over an `IHttpClientFactory`-managed handler (so DNS/handler rotation works); the OAuth token is shared per connection via its `AkeneoTokenCache`.

### `Get`

```csharp
AkeneoClient Get(string name = "default")
```

Returns a client for the named connection (default: `"default"`).

## `AkeneoClientServiceCollectionExtensions`

DI registration for the resource-oriented `AkeneoClient`.

### `AddAkeneoClient`

```csharp
static IServiceCollection AddAkeneoClient(IServiceCollection services, string name, AkeneoRestApiSettings settings)
```

Registers a named Akeneo connection. Resolve clients via `IAkeneoClientFactory`; the connection named `"default"` also resolves as a plain `AkeneoClient` dependency.

- `services` — The service collection.
- `name` — Connection name (e.g. `"default"`, `"sandbox"`).
- `settings` — Connection settings.

### `AddAkeneoClient`

```csharp
static IServiceCollection AddAkeneoClient(IServiceCollection services, string name, IConfiguration configuration)
```

Registers a named Akeneo connection from configuration (binds `AkeneoRestApiSettings` from `configuration`).

### `AddAkeneoClient`

```csharp
static IServiceCollection AddAkeneoClient(IServiceCollection services, IConfiguration configuration)
```

Registers the default connection from configuration.

## `Page<T>`

One page of a paginated Akeneo listing. Enumerate it for the items; call `GetNextAsync` to continue — the page knows its own continuation strategy (page number or `search_after` cursor), so callers never handle either.

- `int? TotalCount` — Total item count across all pages — populated only when the query asked for `WithCount`.
- `bool HasNext` — Whether a further page exists.
- `int Count`
- `T this[int index]`

### `GetNextAsync`

```csharp
Task<Page<T>> GetNextAsync(CancellationToken ct = default)
```

Fetches the next page, or returns `null` when this was the last one.

### `GetEnumerator`

```csharp
IEnumerator<T> GetEnumerator()
```


## `BulkResult`

The outcome of an `UpsertManyAsync` call: one `BulkItemResult` per submitted item, in order. A bulk call does not throw for individual rejections — check `AllSucceeded` / `Failures`.

- `bool AllSucceeded` — True when every item was created (201) or updated (204).
- `IEnumerable<BulkItemResult> Failures` — The rejected items (typically 422 with `Message`/`Errors`).
- `int Count`
- `BulkItemResult this[int index]`

### `GetEnumerator`

```csharp
IEnumerator<BulkItemResult> GetEnumerator()
```


## `ListQuery`

Query record for plain paginated listings (channels, locales, currencies, groups, options, association types).

- `bool WithCount` — Requests the total item count (populates `TotalCount`).
- `int PageSize` — Items per page (1–100).

### `<Clone>$`

```csharp
ListQuery <Clone>$()
```


## `SearchListQuery`

Query record for family and attribute-group listings.

- `string Search` — Raw Akeneo search filter JSON.
- `bool WithCount` — Requests the total item count.
- `int PageSize` — Items per page (1–100).

### `<Clone>$`

```csharp
SearchListQuery <Clone>$()
```


## `AttributeQuery`

Query record for attribute listings.

- `string Search` — Raw Akeneo search filter JSON.
- `bool WithCount` — Requests the total item count.
- `bool WithTableSelectOptions` — Includes select options for table attributes.
- `int PageSize` — Items per page (1–100).

### `<Clone>$`

```csharp
AttributeQuery <Clone>$()
```


## `CategoryQuery`

Query record for category listings.

- `string Search` — Raw Akeneo search filter JSON.
- `bool WithCount` — Requests the total item count.
- `bool WithPosition` — Includes each category's position within its tree.
- `bool WithEnrichedAttributes` — Includes enriched-category attribute values.
- `int PageSize` — Items per page (1–100).

### `<Clone>$`

```csharp
CategoryQuery <Clone>$()
```


## `ProductQuery`

Query record for product and product-model listings, covering every parameter the Akeneo spec defines for the list endpoints. New spec parameters are added here without breaking callers. Pagination is handled by the client — never set page/cursor values.

- `string Search` — Raw Akeneo search filter JSON, e.g. `{"enabled":[{"operator":"=","value":true}]}`.
- `string Scope` — Channel scope: filters values and completeness to this channel.
- `IReadOnlyList<string> Locales` — Restricts returned values to these locale codes.
- `IReadOnlyList<string> Attributes` — Restricts returned values to these attribute codes.
- `string SearchScope` — Channel used when the search filter needs a scope (`search_scope`).
- `string SearchLocale` — Locale used when the search filter needs a locale (`search_locale`).
- `bool ConvertMeasurements` — Converts metric values into the channel's conversion units.
- `bool WithCount` — Requests the total item count (populates `TotalCount`; may cost server time on large catalogs).
- `bool WithAttributeOptions` — Enriches select/multiselect values with option labels (`linked_data`).
- `bool WithAssetShareLinks` — Populates `linked_data` on asset_collection values with CDN share links.
- `bool WithEnabledAssetsOnly` — Restricts asset_collection values to enabled assets.
- `bool WithQualityScores` — Includes quality scores per channel/locale.
- `bool WithCompletenesses` — Includes completeness percentages per channel/locale (products only).
- `bool WithRootParent` — Includes the root parent model code (variant products only).
- `bool WithWorkflowExecutionStatuses` — Includes workflow execution statuses (Enterprise workflow feature).
- `int PageSize` — Items per page/request (1–100).

### `<Clone>$`

```csharp
ProductQuery <Clone>$()
```


## `MediaFileQuery`

Query record for product media file listings.

- `bool WithCount` — Requests the total item count (populates `TotalCount`).
- `int PageSize` — Items per page (1–100).

### `<Clone>$`

```csharp
MediaFileQuery <Clone>$()
```


## `RecordQuery`

Query record for reference-entity record listings (keyset pagination).

- `string Search` — Raw Akeneo search filter JSON.
- `string Channel` — Channel filter for scopable record values.
- `IReadOnlyList<string> Locales` — Restricts returned values to these locale codes.

### `<Clone>$`

```csharp
RecordQuery <Clone>$()
```


## `AssetQuery`

Query record for asset listings (keyset pagination).

- `string Search` — Raw Akeneo search filter JSON.
- `int PageSize` — Items per request (1–100).

### `<Clone>$`

```csharp
AssetQuery <Clone>$()
```


## `WorkflowTaskQuery`

Query record for workflow task listings.

- `string Search` — Raw Akeneo search filter JSON.
- `bool WithAttributes` — Includes attribute values in the response.
- `int PageSize` — Items per page (1–100).

### `<Clone>$`

```csharp
WorkflowTaskQuery <Clone>$()
```


## `RuleQuery`

Query record for rule-definition listings.

- `bool WithCount` — Requests the total item count.
- `IReadOnlyList<string> Codes` — Filters by rule codes.
- `string Type` — Filters by rule type.
- `string ExecutionType` — Filters by execution type.
- `bool? Enabled` — Filters by enabled state.
- `int PageSize` — Items per page (1–100).

### `<Clone>$`

```csharp
RuleQuery <Clone>$()
```


## `Value`

Typed builders for attribute value data — write values without hand-assembling dictionaries. Shapes follow the instance-confirmed tables in `docs/api/`.

### `Text`

```csharp
static ValueData Text(string text)
```

Text / textarea / identifier data.

### `Boolean`

```csharp
static ValueData Boolean(bool value)
```

Boolean data.

### `Number`

```csharp
static ValueData Number(decimal value)
```

Number data (serialised culture-invariantly).

### `Date`

```csharp
static ValueData Date(DateOnly date)
```

Date data (`pim_catalog_date`), formatted `yyyy-MM-dd`.

### `Option`

```csharp
static ValueData Option(string code)
```

Simple-select / reference-data option code.

### `Options`

```csharp
static ValueData Options(string[] codes)
```

Multi-select / reference-data option codes.

### `Metric`

```csharp
static ValueData Metric(decimal amount, string unit)
```

Metric data, e.g. `Value.Metric(12.5m, "KILOGRAM")`.

### `Prices`

```csharp
static ValueData Prices(ValueTuple<string, decimal>[] prices)
```

Price-collection data, e.g. `Value.Prices(("EUR", 42.00m), ("USD", 45.00m))`.

### `MediaCode`

```csharp
static ValueData MediaCode(string code)
```

A media-file code (image/file attributes).

### `Assets`

```csharp
static ValueData Assets(string[] assetCodes)
```

Asset codes for an asset_collection attribute.

### `Raw`

```csharp
static ValueData Raw(object? data)
```

Escape hatch: raw data serialised as-is.

## `ValueData`

Opaque wrapper for value data produced by the `Value` builders.

## `AttributeValue`

A read view over one `ProductValue`: typed accessors over the polymorphic `Data` (no serializer round-trips for scalars).

- `ProductValue Raw` — The underlying value (locale, scope, raw data, linked data).
- `string Locale` — Locale this value applies to, or `null`.
- `string Scope` — Channel scope this value applies to, or `null`.

### `TryAsText`

```csharp
bool TryAsText(String& text)
```


### `TryAsBoolean`

```csharp
bool TryAsBoolean(Boolean& value)
```


### `TryAsNumber`

```csharp
bool TryAsNumber(Decimal& value)
```


### `TryAsMetric`

```csharp
bool TryAsMetric(MetricValue& metric)
```


### `TryAsPrices`

```csharp
bool TryAsPrices(IReadOnlyList`1& prices)
```


### `TryAsStrings`

```csharp
bool TryAsStrings(IReadOnlyList`1& values)
```


### `AsString`

```csharp
string AsString()
```

Best-effort string projection (see `GetStringData`).

## `PriceValue`

One price entry of a `pim_catalog_price_collection` value.

- `string Amount`
- `string Currency`

### `<Clone>$`

```csharp
PriceValue <Clone>$()
```


### `Deconstruct`

```csharp
void Deconstruct(String&? Amount, String&? Currency)
```


## `ProductValuesExtensions`

Typed value access for products and product models.

### `GetValue`

```csharp
static AttributeValue? GetValue(IHasProductValues owner, string attribute, string? locale = null, string? scope = null)
```

Returns the value for `attribute` matching the locale/scope pair, or `null`.

### `GetString`

```csharp
static string GetString(IHasProductValues owner, string attribute, string? locale = null, string? scope = null)
```

Shorthand for `GetValue(...)?.AsString()`.

### `SetValue`

```csharp
static void SetValue(IHasProductValues owner, string attribute, ValueData data, string? locale = null, string? scope = null)
```

Sets (replaces or adds) the value for `attribute` at the locale/scope pair. Build `data` with the `Value` builders.

## `MediaTarget`

The typed link target of a media upload — the API requires product and category uploads to say which attribute value the file attaches to. Using a typed target makes the missing-required-part failure mode unrepresentable.

### `Product`

```csharp
static MediaTarget Product(string identifier, string attribute, string? scope = null, string? locale = null)
```

Targets a product attribute value (SKU/identifier-keyed, per the API's upload contract).

- `identifier` — The product identifier (SKU).
- `attribute` — The image/file attribute code.
- `scope` — Channel scope for scopable attributes, or `null`.
- `locale` — Locale for localisable attributes, or `null`.

### `ProductModel`

```csharp
static MediaTarget ProductModel(string code, string attribute, string? scope = null, string? locale = null)
```

Targets a product-model attribute value.

- `code` — The product model code.
- `attribute` — The image/file attribute code.
- `scope` — Channel scope for scopable attributes, or `null`.
- `locale` — Locale for localisable attributes, or `null`.

### `Category`

```csharp
static MediaTarget Category(string code, string attributeCode, string? channel = null, string? locale = null)
```

Targets an enriched-category attribute value.

- `code` — The category code.
- `attributeCode` — The category attribute code.
- `channel` — Channel for scopable attributes, or `null`.
- `locale` — Locale for localisable attributes, or `null`.

## `Feature`

Optional Akeneo features whose availability depends on the tenant's plan/token.

- `CatalogsForApps` — Catalogs for Apps (requires an app token).
- `Workflows` — Workflows (Enterprise). Also gates product drafts/proposals.
- `RulesEngine` — Rules Engine (Enterprise).
- `ReferenceEntities` — Reference entities (Enterprise).
- `AssetManager` — Asset Manager (Enterprise).
- `UiExtensions` — UI extensions.
- `DataArchitect` — Data Architect agent (modelization suggestions).

## `AkeneoAsyncEnumerableExtensions`

Minimal LINQ-style helpers for `IAsyncEnumerable` so materialising a stream needs no extra package (`await client.Products.StreamAsync(q).ToListAsync(ct)`).

### `ToListAsync`

```csharp
static Task<List<T>> ToListAsync(IAsyncEnumerable<T?> source, CancellationToken ct = default)
```


### `CountAsync`

```csharp
static Task<int> CountAsync(IAsyncEnumerable<T?> source, CancellationToken ct = default)
```


### `FirstOrDefaultAsync`

```csharp
static Task<T> FirstOrDefaultAsync(IAsyncEnumerable<T?> source, CancellationToken ct = default)
```


