# ReferenceEntities — OpenAkeneo.RestApiClient

The `client.ReferenceEntities` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Hierarchy: reference **entity** → **attributes** → attribute **options** → **records**:
  `client.ReferenceEntities["brand"].Records["nike"]`. Nothing in this domain is deletable via
  the API — plan codes accordingly.
- `ReferenceEntityAttribute.Type` literals (instance-confirmed): `text`, `text_area`, `number`,
  `yes_no`, `single_option`, `multiple_options`, `image`, `reference_entity_single_link`,
  `reference_entity_multiple_links`. `ValidationRule` literals (text types): `none`, `email`,
  `url`, `regexp`.
- Record value `Data` shapes: `text`/`text_area`/`single_option` → `string`; `number` →
  `long`/`double`; `yes_no` → `bool`; `multiple_options`/`reference_entity_multiple_links` →
  list of `string`; `image` → media-file code; `reference_entity_single_link` → record code.
- Server-managed on `ReferenceEntityRecord`: `ReferenceEntityCode`, `Created`, `Updated` —
  omit from writes.
- All listings paginate by `search_after` cursor only.
- `AllRecords` (records across all entities) is **search-index backed and eventually
  consistent**: records created moments ago may take seconds to appear. The per-entity
  `Records` accessor is strongly consistent — prefer it for read-after-write.
- `MediaFiles.UploadAsync` needs no link target; attach the returned code to a record value.

## `ReferenceEntitiesResource`

Reference entities, their attributes/options, records, and media files. All listings in this domain paginate via `search_after` cursors. Nothing here is deletable via the API.

- `AllReferenceEntityRecordsResource AllRecords` — Records across ALL reference entities (native endpoint `GET /reference-entities/records`). Search-index backed and eventually consistent — prefer per-entity `Records` for read-after-write.
- `ReferenceEntityMediaFilesResource MediaFiles` — Reference-entity media files (download; upload needs no link target).
- `ReferenceEntityHandle this[string code]` — A handle on one reference entity by its code.

### `ListAsync`

```csharp
Task<Page<ReferenceEntity>> ListAsync(CancellationToken ct = default)
```

Returns one page of reference entities; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<ReferenceEntity> StreamAsync(CancellationToken ct = default)
```

Streams all reference entities lazily.

### `UpsertAsync`

```csharp
Task<ReferenceEntity> UpsertAsync(ReferenceEntity entity, CancellationToken ct = default)
```

Creates or updates one reference entity (PATCH-merge), then returns the refreshed entity.

## `AllReferenceEntityRecordsResource`

Records across all reference entities (search-index backed, eventually consistent).

### `ListAsync`

```csharp
Task<Page<ReferenceEntityRecord>> ListAsync(string? referenceEntity = null, RecordQuery? query = null, CancellationToken ct = default)
```

Returns one page of records; continue with `GetNextAsync`.

- `referenceEntity` — Optional reference-entity code filter.
- `query` — Query options; `null` for defaults.

### `StreamAsync`

```csharp
IAsyncEnumerable<ReferenceEntityRecord> StreamAsync(string? referenceEntity = null, RecordQuery? query = null, CancellationToken ct = default)
```

Streams all matching records lazily.

- `referenceEntity` — Optional reference-entity code filter.
- `query` — Query options; `null` for defaults.

## `ReferenceEntityMediaFilesResource`

Reference-entity media files.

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

Uploads a media file and returns the created media-file code (no link target needed).

### `UploadAsync`

```csharp
Task<string> UploadAsync(Stream content, string fileName, string contentType, CancellationToken ct = default)
```

Uploads a media file from a stream (buffered internally so retries stay safe) and returns the created code.

## `ReferenceEntityHandle`

One reference entity by code, with attributes and records.

- `ReferenceEntityAttributesAccessor Attributes` — The attributes of this reference entity.
- `ReferenceEntityRecordsAccessor Records` — The records of this reference entity (strongly consistent — prefer over `AllRecords` for read-after-write).

### `GetAsync`

```csharp
Task<ReferenceEntity> GetAsync(CancellationToken ct = default)
```

Fetches the reference entity; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<ReferenceEntity> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the reference entity, or `null` when it does not exist.

## `ReferenceEntityAttributesAccessor`

The attributes of one reference entity.

- `ReferenceEntityAttributeHandle this[string code]` — A handle on one attribute by its code.

### `ListAsync`

```csharp
Task<ReferenceEntityAttributeList> ListAsync(CancellationToken ct = default)
```

Returns all attributes (the endpoint is not paginated).

### `UpsertAsync`

```csharp
Task<ReferenceEntityAttribute> UpsertAsync(ReferenceEntityAttribute attribute, CancellationToken ct = default)
```

Creates or updates one attribute (PATCH-merge), then returns the refreshed entity.

## `ReferenceEntityRecordsAccessor`

The records of one reference entity.

- `ReferenceEntityRecordHandle this[string code]` — A handle on one record by its code.

### `ListAsync`

```csharp
Task<Page<ReferenceEntityRecord>> ListAsync(RecordQuery? query = null, CancellationToken ct = default)
```

Returns one page of records; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<ReferenceEntityRecord> StreamAsync(RecordQuery? query = null, CancellationToken ct = default)
```

Streams all matching records lazily.

### `UpsertAsync`

```csharp
Task<ReferenceEntityRecord> UpsertAsync(ReferenceEntityRecord record, CancellationToken ct = default)
```

Creates or updates one record (PATCH-merge), then returns the refreshed entity.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<ReferenceEntityRecord> records, CancellationToken ct = default)
```

Creates or updates many records in one HTTP call per 100 items (JSON-array batch).

## `ReferenceEntityAttributeHandle`

One reference-entity attribute, with its options.

- `ReferenceEntityAttributeOptionsAccessor Options` — The options of this (single/multiple-option) attribute.

### `GetAsync`

```csharp
Task<ReferenceEntityAttribute> GetAsync(CancellationToken ct = default)
```

Fetches the attribute; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<ReferenceEntityAttribute> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the attribute, or `null` when it does not exist.

## `ReferenceEntityRecordHandle`

One reference-entity record by code.

### `GetAsync`

```csharp
Task<ReferenceEntityRecord> GetAsync(CancellationToken ct = default)
```

Fetches the record; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<ReferenceEntityRecord> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the record, or `null` when it does not exist.

## `ReferenceEntityAttributeOptionsAccessor`

The options of one reference-entity attribute.

### `ListAsync`

```csharp
Task<ReferenceEntityAttributeOptionList> ListAsync(CancellationToken ct = default)
```

Returns all options (the endpoint is not paginated).

### `GetAsync`

```csharp
Task<ReferenceEntityAttributeOption> GetAsync(string code, CancellationToken ct = default)
```

Fetches one option by code; throws `AkeneoApiException` (incl. 404).

### `UpsertAsync`

```csharp
Task<ReferenceEntityAttributeOption> UpsertAsync(ReferenceEntityAttributeOption option, CancellationToken ct = default)
```

Creates or updates one option (PATCH-merge), then returns the refreshed entity.

