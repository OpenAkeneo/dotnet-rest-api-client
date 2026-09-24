**Core notes:**
- One `AkeneoClient` per connection. DI (`AddAkeneoClient`) shares one OAuth token across all
  resolutions; named connections via `AddAkeneoClient(name, settings)` + `IAkeneoClientFactory`.
  A directly-constructed client owns its `HttpClient` — dispose it.
- The verb grammar (`GetAsync`/`GetOrDefaultAsync`/`ListAsync`/`StreamAsync`/`UpsertAsync`/
  `UpsertManyAsync`/`CreateAsync`/`DeleteAsync`) is uniform across resources — see llms.txt
  pattern 2.
- `Page<T>` implements `IReadOnlyList<T>` and continues itself (`HasNext`/`GetNextAsync`);
  `TotalCount` is populated only when the query sets `WithCount = true`.
- `UpsertManyAsync` chunks at 100 items per HTTP call; `BulkResult.Failures` carries per-item
  422 rejections (`Line` numbers are absolute across chunks). Referenced codes must exist
  before the batch runs; a missing reference rejects that line, the rest still apply.
- Value builders serialise culture-invariantly (`Value.Metric(12.5m, ...)` is `"12.5"` under
  any thread culture). `TryAs*` readers return `false` for mismatched shapes instead of
  throwing; `Raw` exposes the untyped `ProductValue` underneath.
- `MediaTarget` validates its kind at the call site: a `MediaTarget.Category` passed to a
  product upload throws `ArgumentException` before any I/O.
- The flat `AkeneoContext` remains fully supported, delegating into this facade. It is not
  `[Obsolete]` — but it is frozen: new capabilities land on `AkeneoClient` only. See
  migration.md; `context.Client` bridges an existing context to the facade.
