# Currencies — OpenAkeneo.RestApiClient

The `client.Currencies` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Currencies are **read-only** in the API (enable/disable them in the PIM UI).

## `CurrenciesResource`

Currencies (read-only in the API).

### `GetAsync`

```csharp
Task<Currency> GetAsync(string code, CancellationToken ct = default)
```

Fetches one currency by code; throws `AkeneoApiException` (incl. 404).

### `ListAsync`

```csharp
Task<Page<Currency>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
```

Returns one page of currencies; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<Currency> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
```

Streams all currencies lazily across all pages.

