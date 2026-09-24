# AssociationTypes — OpenAkeneo.RestApiClient

The `client.AssociationTypes` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

## `AssociationTypesResource`

Association types.

- `AssociationTypeHandle this[string code]` — A handle on one association type by its code.

### `ListAsync`

```csharp
Task<Page<AssociationType>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
```

Returns one page of association types; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<AssociationType> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
```

Streams all association types lazily across all pages.

### `UpsertAsync`

```csharp
Task<AssociationType> UpsertAsync(AssociationType associationType, CancellationToken ct = default)
```

Creates or updates one association type (PATCH-merge), then returns the refreshed entity.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<AssociationType> associationTypes, CancellationToken ct = default)
```

Creates or updates many association types in one HTTP call per 100 items.

### `CreateAsync`

```csharp
Task<AssociationType> CreateAsync(AssociationType associationType, CancellationToken ct = default)
```

Creates a new association type via POST (fails with 422 if it already exists).

## `AssociationTypeHandle`

One association type by code.

### `GetAsync`

```csharp
Task<AssociationType> GetAsync(CancellationToken ct = default)
```

Fetches the association type; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<AssociationType> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the association type, or `null` when it does not exist.

