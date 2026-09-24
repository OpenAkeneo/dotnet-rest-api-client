# Rules — OpenAkeneo.RestApiClient

The `client.Rules` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Rules Engine (Enterprise) — probe with `Capabilities.HasAsync(Feature.RulesEngine)`.
- `RuleDefinition.Conditions`/`Actions`/`Triggers` are polymorphic (`object?`) — shape per the
  Akeneo rule format; the client does not validate them.
- **Caution:** an `Enabled` rule executes against real catalog data. When experimenting, set
  `Enabled = false` explicitly.
- `UpsertAsync` uses PUT: it **replaces** the whole rule, unlike the PATCH-merge semantics
  everywhere else.

## `RulesResource`

Rule definitions (Rules Engine, Enterprise). Caution: an enabled rule executes against real catalog data.

- `RuleHandle this[string code]` — A handle on one rule by its code.

### `ListAsync`

```csharp
Task<Page<RuleDefinition>> ListAsync(RuleQuery? query = null, CancellationToken ct = default)
```

Returns one page of rule definitions; continue with `GetNextAsync`.

### `StreamAsync`

```csharp
IAsyncEnumerable<RuleDefinition> StreamAsync(RuleQuery? query = null, CancellationToken ct = default)
```

Streams all matching rule definitions lazily across all pages.

### `UpsertAsync`

```csharp
Task<RuleDefinition> UpsertAsync(RuleDefinition rule, CancellationToken ct = default)
```

Creates or REPLACES one rule via PUT (unlike the PATCH-merge semantics elsewhere, the whole rule is replaced), then returns the refreshed entity.

## `RuleHandle`

One rule definition by code.

### `GetAsync`

```csharp
Task<RuleDefinition> GetAsync(CancellationToken ct = default)
```

Fetches the rule; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<RuleDefinition> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the rule, or `null` when it does not exist.

