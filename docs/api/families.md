# Families — OpenAkeneo.RestApiClient

The `client.Families` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

## `FamiliesResource`

Product families and their variants (`this[code].Variants`).

- `FamilyHandle this[string code]` — A handle on one family by its code.

### `ListAsync`

```csharp
Task<Page<Family>> ListAsync(SearchListQuery? query = null, CancellationToken ct = default)
```

Returns one page of families; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<Family> StreamAsync(SearchListQuery? query = null, CancellationToken ct = default)
```

Streams all matching families lazily across all pages.

### `UpsertAsync`

```csharp
Task<Family> UpsertAsync(Family family, CancellationToken ct = default)
```

Creates or updates one family (PATCH-merge), then returns the refreshed entity.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<Family> families, CancellationToken ct = default)
```

Creates or updates many families in one HTTP call per 100 items.

### `CreateAsync`

```csharp
Task<Family> CreateAsync(Family family, CancellationToken ct = default)
```

Creates a new family via POST (fails with 422 if it already exists).

## `FamilyHandle`

One family by code, with its variants.

- `FamilyVariantsAccessor Variants` — The variants (variation-axis definitions) of this family.

### `GetAsync`

```csharp
Task<Family> GetAsync(CancellationToken ct = default)
```

Fetches the family; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<Family> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the family, or `null` when it does not exist.

## `FamilyVariantsAccessor`

The variants of one family.

- `FamilyVariantHandle this[string code]` — A handle on one family variant by its code.

### `ListAsync`

```csharp
Task<Page<FamilyVariant>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
```

Returns one page of variants; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<FamilyVariant> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
```

Streams all variants lazily across all pages.

### `UpsertAsync`

```csharp
Task<FamilyVariant> UpsertAsync(FamilyVariant variant, CancellationToken ct = default)
```

Creates or updates one variant (PATCH-merge), then returns the refreshed entity.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<FamilyVariant> variants, CancellationToken ct = default)
```

Creates or updates many variants in one HTTP call per 100 items.

### `CreateAsync`

```csharp
Task<FamilyVariant> CreateAsync(FamilyVariant variant, CancellationToken ct = default)
```

Creates a new variant via POST (fails with 422 if it already exists).

## `FamilyVariantHandle`

One family variant by code.

### `GetAsync`

```csharp
Task<FamilyVariant> GetAsync(CancellationToken ct = default)
```

Fetches the variant; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<FamilyVariant> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the variant, or `null` when it does not exist.

