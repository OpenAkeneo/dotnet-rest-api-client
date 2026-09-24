# Channels — OpenAkeneo.RestApiClient

The `client.Channels` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Channels are not deletable via the API. Creating one requires existing `CategoryTree`,
  `Currencies`, and `Locales` codes — copy them from an existing channel when unsure.

## `ChannelsResource`

Channels (sales contexts).

- `ChannelHandle this[string code]` — A handle on one channel by its code.

### `ListAsync`

```csharp
Task<Page<Channel>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
```

Returns one page of channels; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<Channel> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
```

Streams all channels lazily across all pages.

### `UpsertAsync`

```csharp
Task<Channel> UpsertAsync(Channel channel, CancellationToken ct = default)
```

Creates or updates one channel (PATCH-merge), then returns the refreshed entity.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<Channel> channels, CancellationToken ct = default)
```

Creates or updates many channels in one HTTP call per 100 items.

### `CreateAsync`

```csharp
Task<Channel> CreateAsync(Channel channel, CancellationToken ct = default)
```

Creates a new channel via POST (fails with 422 if it already exists).

## `ChannelHandle`

One channel by code.

### `GetAsync`

```csharp
Task<Channel> GetAsync(CancellationToken ct = default)
```

Fetches the channel; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<Channel> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the channel, or `null` when it does not exist.

