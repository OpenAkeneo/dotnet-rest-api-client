# Attributes — OpenAkeneo.RestApiClient

The `client.Attributes` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Options live under the attribute handle: `client.Attributes["color"].Options["red"]`.
  Attribute groups share this namespace: `client.Attributes.Groups["marketing"]`.
- `AkeneoAttribute.Type` literals (instance-confirmed): `pim_catalog_text`, `pim_catalog_textarea`,
  `pim_catalog_identifier`, `pim_catalog_number`, `pim_catalog_boolean`, `pim_catalog_date`,
  `pim_catalog_simpleselect`, `pim_catalog_multiselect`, `pim_catalog_price_collection`,
  `pim_catalog_metric`, `pim_catalog_file`, `pim_catalog_image`, `pim_catalog_asset_collection`,
  `pim_catalog_table`, `pim_reference_data_simpleselect`, `pim_reference_data_multiselect`.
- Metric attributes need `MetricFamily` + `DefaultMetricUnit` (e.g. `"Weight"`/`"KILOGRAM"`).
- Attributes, options and groups are not deletable via the API — plan codes accordingly.

## `AttributesResource`

Product attributes, their options (`this[code].Options`), and attribute groups (`Groups`).

- `AttributeGroupsResource Groups` — Attribute groups — related to attributes, so they share this namespace.
- `AttributeHandle this[string code]` — A handle on one attribute by its code (options via `this[code].Options`).

### `ListAsync`

```csharp
Task<Page<AkeneoAttribute>> ListAsync(AttributeQuery? query = null, CancellationToken ct = default)
```

Returns one page of attributes; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<AkeneoAttribute> StreamAsync(AttributeQuery? query = null, CancellationToken ct = default)
```

Streams all matching attributes lazily across all pages.

### `UpsertAsync`

```csharp
Task<AkeneoAttribute> UpsertAsync(AkeneoAttribute attribute, CancellationToken ct = default)
```

Creates or updates one attribute (PATCH-merge), then returns the refreshed entity.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<AkeneoAttribute> attributes, CancellationToken ct = default)
```

Creates or updates many attributes in one HTTP call per 100 items.

### `CreateAsync`

```csharp
Task<AkeneoAttribute> CreateAsync(AkeneoAttribute attribute, CancellationToken ct = default)
```

Creates a new attribute via POST (fails with 422 if it already exists).

## `AttributeGroupsResource`

Attribute groups.

- `AttributeGroupHandle this[string code]` — A handle on one attribute group by its code.

### `ListAsync`

```csharp
Task<Page<AttributeGroup>> ListAsync(SearchListQuery? query = null, CancellationToken ct = default)
```

Returns one page of attribute groups; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<AttributeGroup> StreamAsync(SearchListQuery? query = null, CancellationToken ct = default)
```

Streams all attribute groups lazily across all pages.

### `UpsertAsync`

```csharp
Task<AttributeGroup> UpsertAsync(AttributeGroup group, CancellationToken ct = default)
```

Creates or updates one attribute group (PATCH-merge), then returns the refreshed entity.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<AttributeGroup> groups, CancellationToken ct = default)
```

Creates or updates many attribute groups in one HTTP call per 100 items.

### `CreateAsync`

```csharp
Task<AttributeGroup> CreateAsync(AttributeGroup group, CancellationToken ct = default)
```

Creates a new attribute group via POST (fails with 422 if it already exists).

## `AttributeHandle`

One attribute by code, with its options.

- `AttributeOptionsAccessor Options` — The options of this (select-type) attribute.

### `GetAsync`

```csharp
Task<AkeneoAttribute> GetAsync(CancellationToken ct = default)
```

Fetches the attribute; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<AkeneoAttribute> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the attribute, or `null` when it does not exist.

## `AttributeGroupHandle`

One attribute group by code.

### `GetAsync`

```csharp
Task<AttributeGroup> GetAsync(CancellationToken ct = default)
```

Fetches the attribute group; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<AttributeGroup> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the attribute group, or `null` when it does not exist.

## `AttributeOptionsAccessor`

The options of one select-type attribute.

- `AttributeOptionHandle this[string code]` — A handle on one option by its code.

### `ListAsync`

```csharp
Task<Page<AttributeOption>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
```

Returns one page of options; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<AttributeOption> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
```

Streams all options lazily across all pages.

### `UpsertAsync`

```csharp
Task<AttributeOption> UpsertAsync(AttributeOption option, CancellationToken ct = default)
```

Creates or updates one option (PATCH-merge), then returns the refreshed entity.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<AttributeOption> options, CancellationToken ct = default)
```

Creates or updates many options in one HTTP call per 100 items.

### `CreateAsync`

```csharp
Task<AttributeOption> CreateAsync(AttributeOption option, CancellationToken ct = default)
```

Creates a new option via POST (fails with 422 if it already exists).

## `AttributeOptionHandle`

One attribute option by code.

### `GetAsync`

```csharp
Task<AttributeOption> GetAsync(CancellationToken ct = default)
```

Fetches the option; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<AttributeOption> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the option, or `null` when it does not exist.

