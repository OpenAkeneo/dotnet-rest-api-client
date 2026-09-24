# Capabilities — OpenAkeneo.RestApiClient

The `client.Capabilities` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- `HasAsync(feature)` probes a cheap endpoint of the feature once and caches the verdict for
  the client's lifetime. Gated responses (401/403/404/406) mean `false`; transient server
  errors (5xx) throw instead of caching a wrong verdict.
- A `false` can also mean the **token** lacks permissions, not just the licence — the answer is
  "can this client use it", which is usually what you want.

## `CapabilitiesResource`

Feature probes: replaces catch-and-parse-message feature detection with a typed check. Probes issue one cheap list request per feature and cache the result for the client's lifetime.

### `HasAsync`

```csharp
Task<bool> HasAsync(Feature feature, CancellationToken ct = default)
```

Whether the tenant/token can use `feature`. The result is cached for this client instance; a licensing change requires a new client to re-probe.

