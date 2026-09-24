# Categories — OpenAkeneo.RestApiClient

The `client.Categories` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Categories are not deletable via the API. New categories need an existing `Parent` code.
- `MediaFiles.UploadAsync` requires `MediaTarget.Category(code, attributeCode, channel, locale)`
  and the enriched-categories feature (template with attributes) on the tenant.
- `this[code].GetAsync(withPosition, withEnrichedAttributes)` — the enrichments are opt-in
  query flags on reads (also on `CategoryQuery` for listings).

## `CategoriesResource`

Categories and their (enriched-category) media files.

- `CategoryMediaFilesResource MediaFiles` — Enriched-category media files (download; upload with `Category`).
- `CategoryHandle this[string code]` — A handle on one category by its code.

### `ListAsync`

```csharp
Task<Page<Category>> ListAsync(CategoryQuery? query = null, CancellationToken ct = default)
```

Returns one page of categories; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<Category> StreamAsync(CategoryQuery? query = null, CancellationToken ct = default)
```

Streams all matching categories lazily across all pages.

### `UpsertAsync`

```csharp
Task<Category> UpsertAsync(Category category, CancellationToken ct = default)
```

Creates or updates one category (PATCH-merge), then returns the refreshed entity.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<Category> categories, CancellationToken ct = default)
```

Creates or updates many categories in one HTTP call per 100 items.

### `CreateAsync`

```csharp
Task<Category> CreateAsync(Category category, CancellationToken ct = default)
```

Creates a new category via POST (fails with 422 if it already exists).

## `CategoryMediaFilesResource`

Enriched-category media files.

### `DownloadAsync`

```csharp
Task<byte[]> DownloadAsync(string filePath, CancellationToken ct = default)
```

Downloads a category media file fully buffered into a byte array.

- `filePath` — The media file path as returned by the category attribute value.

### `OpenReadAsync`

```csharp
Task<Stream> OpenReadAsync(string filePath, CancellationToken ct = default)
```

Opens a category media file as an unbuffered stream. Dispose the stream to release the HTTP response.

- `filePath` — The media file path as returned by the category attribute value.

### `UploadAsync`

```csharp
Task<string> UploadAsync(byte[] content, string fileName, string contentType, MediaTarget target, CancellationToken ct = default)
```

Uploads a category media file and links it to the attribute value described by `target` (`Category` — required by the API; needs the enriched-categories feature).

Returns: The created media-file code.

### `UploadAsync`

```csharp
Task<string> UploadAsync(Stream content, string fileName, string contentType, MediaTarget target, CancellationToken ct = default)
```

Uploads a category media file from a stream (buffered internally so retries stay safe) and links it to `target`.

Returns: The created media-file code.

## `CategoryHandle`

One category by code.

### `GetAsync`

```csharp
Task<Category> GetAsync(bool withPosition = false, bool withEnrichedAttributes = false, CancellationToken ct = default)
```

Fetches the category, optionally with tree position and enriched attribute values.

### `GetOrDefaultAsync`

```csharp
Task<Category> GetOrDefaultAsync(bool withPosition = false, bool withEnrichedAttributes = false, CancellationToken ct = default)
```

Fetches the category, optionally with tree position and enriched attribute values, or `null` when it does not exist.

