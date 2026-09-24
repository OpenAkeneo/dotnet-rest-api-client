# Catalogs — OpenAkeneo.RestApiClient

The `client.Catalogs` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- "Catalogs for Apps" — requires an app token with the feature; classic connection tokens get
  403/404 on every endpoint here (`Capabilities.HasAsync(Feature.CatalogsForApps)`).
- Catalog product listings (`this[id].Products`) paginate by `search_after` only.
- `this[id].Mapped.*RawAsync` return **raw JSON strings** (the shape depends on the catalog's
  mapping schema, so no typed model exists); the mapping schema itself lives under
  `this[id].MappingSchema`.

## `CatalogsResource`

Catalogs for Apps (feature-gated: classic connection tokens get 403/404 here).

- `CatalogHandle this[string id]` — A handle on one catalog by its UUID.

### `ListAsync`

```csharp
Task<Page<Catalog>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
```

Returns one page of catalogs; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<Catalog> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
```

Streams all catalogs lazily across all pages.

### `CreateAsync`

```csharp
Task<Catalog> CreateAsync(Catalog catalog, CancellationToken ct = default)
```

Creates a new catalog and returns the created entity (this POST returns a body).

## `CatalogHandle`

One catalog by UUID, with its product listings and mapping schema.

- `CatalogProductsAccessor Products` — The full product objects belonging to this catalog.
- `CatalogMappedAccessor Mapped` — The mapped-product/model projections (raw JSON — their shape depends on the mapping schema).
- `CatalogMappingSchemaAccessor MappingSchema` — The product mapping schema of this catalog.

### `GetAsync`

```csharp
Task<Catalog> GetAsync(CancellationToken ct = default)
```

Fetches the catalog; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<Catalog> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the catalog, or `null` when it does not exist.

### `UpsertAsync`

```csharp
Task<Catalog> UpsertAsync(Catalog catalog, CancellationToken ct = default)
```

Updates the catalog's properties (PATCH-merge), then returns the refreshed entity.

### `DeleteAsync`

```csharp
Task DeleteAsync(CancellationToken ct = default)
```

Deletes the catalog.

### `DuplicateAsync`

```csharp
Task<Catalog> DuplicateAsync(CancellationToken ct = default)
```

Duplicates the catalog and returns the new one.

## `CatalogProductsAccessor`

Products (and product UUIDs) of one catalog. Keyset pagination only.

### `GetAsync`

```csharp
Task<ProductUuid> GetAsync(string uuid, CancellationToken ct = default)
```

Fetches one catalog product by UUID.

### `ListAsync`

```csharp
Task<Page<ProductUuid>> ListAsync(int pageSize = 100, CancellationToken ct = default)
```

Returns one page of full product objects; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<ProductUuid> StreamAsync(int pageSize = 100, CancellationToken ct = default)
```

Streams all full product objects lazily.

### `ListUuidsAsync`

```csharp
Task<Page<string>> ListUuidsAsync(int pageSize = 100, CancellationToken ct = default)
```

Returns one page of product UUID strings.

### `StreamUuidsAsync`

```csharp
IAsyncEnumerable<string> StreamUuidsAsync(int pageSize = 100, CancellationToken ct = default)
```

Streams all product UUID strings lazily.

## `CatalogMappedAccessor`

Mapped products/models of one catalog (raw JSON responses by design).

### `GetProductsRawAsync`

```csharp
Task<string> GetProductsRawAsync(int pageSize = 100, string? searchAfter = null, CancellationToken ct = default)
```

Returns a raw JSON page of mapped products (shape depends on the mapping schema).

### `GetModelsRawAsync`

```csharp
Task<string> GetModelsRawAsync(int pageSize = 100, string? searchAfter = null, CancellationToken ct = default)
```

Returns a raw JSON page of mapped product models.

### `GetModelVariantsRawAsync`

```csharp
Task<string> GetModelVariantsRawAsync(string modelCode, int pageSize = 100, string? searchAfter = null, CancellationToken ct = default)
```

Returns a raw JSON page of the mapped variants of one model.

## `CatalogMappingSchemaAccessor`

The product mapping schema of one catalog.

### `GetAsync`

```csharp
Task<CatalogMappingSchema> GetAsync(CancellationToken ct = default)
```

Fetches the mapping schema.

### `SetAsync`

```csharp
Task SetAsync(string schemaJson, CancellationToken ct = default)
```

Creates or replaces the mapping schema (raw JSON body per the Akeneo mapping format).

### `DeleteAsync`

```csharp
Task DeleteAsync(CancellationToken ct = default)
```

Deletes the mapping schema.

