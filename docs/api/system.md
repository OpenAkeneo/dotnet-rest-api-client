# System — OpenAkeneo.RestApiClient

The `client.System` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Instance metadata and user permissions. `GetOverviewAsync` returns the REST API root HAL
  document (top-level navigation links).

## `SystemResource`

Instance metadata: system information, API overview, user permissions.

### `GetInformationAsync`

```csharp
Task<SystemInformation> GetInformationAsync(CancellationToken ct = default)
```

Fetches system information (version, edition).

### `GetOverviewAsync`

```csharp
Task<ApiOverview> GetOverviewAsync(CancellationToken ct = default)
```

Fetches the REST API root overview (top-level navigation links).

### `GetUserChannelPermissionsAsync`

```csharp
Task<UserChannelsPermissions> GetUserChannelPermissionsAsync(string userUuid, CancellationToken ct = default)
```

Fetches the channel permissions of one user.

### `GetUserLocalePermissionsAsync`

```csharp
Task<UserLocalesPermissions> GetUserLocalePermissionsAsync(string userUuid, CancellationToken ct = default)
```

Fetches the locale permissions of one user.

