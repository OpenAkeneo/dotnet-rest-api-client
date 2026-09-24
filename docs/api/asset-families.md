# AssetFamilies — OpenAkeneo.RestApiClient

The `client.AssetFamilies` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Hierarchy: asset **family** → asset **attributes** → attribute **options** → **assets**:
  `client.AssetFamilies["packshots"].Assets["a1"]`. Families and attributes are not deletable
  via the API; assets are (`Assets[code].DeleteAsync()`).
- `AssetAttribute.Type` literals (instance-confirmed): `text`, `media_file`, `number`,
  `boolean`, `single_option`, `multiple_options`. `MediaType` literals (for `media_file`):
  `image`, `pdf`, `youtube`, `vimeo`, `other`.
- `AssetValue.Data` shapes by attribute type: `text`/`single_option` → `string`;
  `media_file` → `string` media-file code (plus `Links` download hrefs and `LinkedData` file
  metadata — both server-managed, never write them); `number` → `long`/`double`;
  `boolean` → `bool`; `multiple_options` → list of `string`.
- Server-managed on `Asset`: `Created`, `Updated` — returned on reads, omit from writes.
- Asset lists paginate by `search_after` cursor only (no page numbers).
- `MediaFiles.UploadAsync` needs no link target; attach the returned code to an asset value
  afterwards via `Assets.UpsertAsync`. The code round-trips byte-for-byte through
  `MediaFiles.DownloadAsync`/`OpenReadAsync`.

## `AssetFamiliesResource`

Asset families, their attributes/options, assets, and asset media files. Listings paginate via `search_after` cursors. Assets are deletable; families and attributes are not.

- `AssetMediaFilesResource MediaFiles` — Asset media files (upload needs no link target; attach the returned code to an asset value).
- `AssetFamilyHandle this[string code]` — A handle on one asset family by its code.

### `ListAsync`

```csharp
Task<Page<AssetFamily>> ListAsync(CancellationToken ct = default)
```

Returns one page of asset families; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<AssetFamily> StreamAsync(CancellationToken ct = default)
```

Streams all asset families lazily.

### `UpsertAsync`

```csharp
Task<AssetFamily> UpsertAsync(AssetFamily family, CancellationToken ct = default)
```

Creates or updates one asset family (PATCH-merge), then returns the refreshed entity.

## `AssetMediaFilesResource`

Asset media files (cross-family).

### `DownloadAsync`

```csharp
Task<byte[]> DownloadAsync(string code, CancellationToken ct = default)
```

Downloads a media file fully buffered into a byte array.

### `OpenReadAsync`

```csharp
Task<Stream> OpenReadAsync(string code, CancellationToken ct = default)
```

Opens a media file as an unbuffered stream. Dispose the stream to release the HTTP response.

### `UploadAsync`

```csharp
Task<string> UploadAsync(byte[] content, string fileName, string contentType, CancellationToken ct = default)
```

Uploads a media file and returns the created media-file code (no link target needed; attach the code to an asset value afterwards).

### `UploadAsync`

```csharp
Task<string> UploadAsync(Stream content, string fileName, string contentType, CancellationToken ct = default)
```

Uploads a media file from a stream (buffered internally so retries stay safe) and returns the created code.

## `AssetFamilyHandle`

One asset family by code, with attributes and assets.

- `AssetAttributesAccessor Attributes` — The attributes of this asset family.
- `AssetsAccessor Assets` — The assets of this asset family.

### `GetAsync`

```csharp
Task<AssetFamily> GetAsync(CancellationToken ct = default)
```

Fetches the asset family; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<AssetFamily> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the asset family, or `null` when it does not exist.

## `AssetAttributesAccessor`

The attributes of one asset family.

- `AssetAttributeHandle this[string code]` — A handle on one asset attribute by its code.

### `ListAsync`

```csharp
Task<AssetAttributeList> ListAsync(CancellationToken ct = default)
```

Returns all attributes (the endpoint is not paginated).

### `UpsertAsync`

```csharp
Task<AssetAttribute> UpsertAsync(AssetAttribute attribute, CancellationToken ct = default)
```

Creates or updates one attribute (PATCH-merge), then returns the refreshed entity.

## `AssetsAccessor`

The assets of one asset family.

- `AssetHandle this[string code]` — A handle on one asset by its code.

### `ListAsync`

```csharp
Task<Page<Asset>> ListAsync(AssetQuery? query = null, CancellationToken ct = default)
```

Returns one page of assets; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<Asset> StreamAsync(AssetQuery? query = null, CancellationToken ct = default)
```

Streams all matching assets lazily.

### `UpsertAsync`

```csharp
Task<Asset> UpsertAsync(Asset asset, CancellationToken ct = default)
```

Creates or updates one asset (PATCH-merge), then returns the refreshed entity.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<Asset> assets, CancellationToken ct = default)
```

Creates or updates many assets in one HTTP call per 100 items (JSON-array batch).

## `AssetAttributeHandle`

One asset attribute, with its options.

- `AssetAttributeOptionsAccessor Options` — The options of this (single/multiple-option) attribute.

### `GetAsync`

```csharp
Task<AssetAttribute> GetAsync(CancellationToken ct = default)
```

Fetches the attribute; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<AssetAttribute> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the attribute, or `null` when it does not exist.

## `AssetHandle`

One asset by code.

### `GetAsync`

```csharp
Task<Asset> GetAsync(CancellationToken ct = default)
```

Fetches the asset; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<Asset> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the asset, or `null` when it does not exist.

### `DeleteAsync`

```csharp
Task DeleteAsync(CancellationToken ct = default)
```

Deletes the asset.

## `AssetAttributeOptionsAccessor`

The options of one asset attribute.

### `ListAsync`

```csharp
Task<AssetAttributeOptionList> ListAsync(CancellationToken ct = default)
```

Returns all options (the endpoint is not paginated).

### `GetAsync`

```csharp
Task<AssetAttributeOption> GetAsync(string code, CancellationToken ct = default)
```

Fetches one option by code; throws `AkeneoApiException` (incl. 404).

### `UpsertAsync`

```csharp
Task<AssetAttributeOption> UpsertAsync(AssetAttributeOption option, CancellationToken ct = default)
```

Creates or updates one option (PATCH-merge), then returns the refreshed entity.

