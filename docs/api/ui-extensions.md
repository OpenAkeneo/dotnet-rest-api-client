# UiExtensions — OpenAkeneo.RestApiClient

The `client.UiExtensions` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Feature/plan-gated (`Capabilities.HasAsync(Feature.UiExtensions)`).
- `ListAsync` returns a bare array (the endpoint is not HAL-paginated).
- `this[uuid].UpdateWithFileAsync` updates `sdk_script` extensions via multipart; string fields
  use the API's multipart names (`name`, `version`, `configuration[default_label]`, …).

## `UiExtensionsResource`

UI extensions (feature/plan-gated).

- `UiExtensionHandle this[string uuid]` — A handle on one extension by its UUID.

### `ListAsync`

```csharp
Task<List<Extension>> ListAsync(CancellationToken ct = default)
```

Returns all extensions (the endpoint returns a bare array, not a HAL page).

### `CreateAsync`

```csharp
Task<Extension> CreateAsync(Extension extension, CancellationToken ct = default)
```

Creates a new extension and returns the created entity (with its server-assigned UUID).

## `UiExtensionHandle`

One UI extension by UUID.

### `UpsertAsync`

```csharp
Task<Extension> UpsertAsync(Extension extension, CancellationToken ct = default)
```

Updates the extension and returns the updated entity.

### `UpdateWithFileAsync`

```csharp
Task<string> UpdateWithFileAsync(byte[] fileBytes, string fileName, IReadOnlyDictionary<string, string>? fields = null, string contentType = "text/javascript", CancellationToken ct = default)
```

Updates an sdk_script extension with a file upload; string fields use the API's multipart names.

### `DeleteAsync`

```csharp
Task DeleteAsync(CancellationToken ct = default)
```

Deletes the extension.

