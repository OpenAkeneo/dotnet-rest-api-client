# Locales — OpenAkeneo.RestApiClient

The `client.Locales` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Locales are **read-only** in the API (enable/disable them in the PIM UI).

## `LocalesResource`

Locales (read-only in the API).

### `GetAsync`

```csharp
Task<Locale> GetAsync(string code, CancellationToken ct = default)
```

Fetches one locale by code; throws `AkeneoApiException` (incl. 404).

### `ListAsync`

```csharp
Task<Page<Locale>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
```

Returns one page of locales; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<Locale> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
```

Streams all locales lazily across all pages.

