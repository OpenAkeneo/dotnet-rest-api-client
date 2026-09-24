# DataArchitect — OpenAkeneo.RestApiClient

The `client.DataArchitect` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Data Architect modelization endpoints are feature/plan-gated
  (`Capabilities.HasAsync(Feature.DataArchitect)`).
- Request/response bodies are raw JSON strings (frontier endpoints whose schemas are still
  loose).

## `DataArchitectResource`

Data Architect agent (modelization suggestions; frontier endpoints — raw JSON in/out).

### `ListSuggestionsAsync`

```csharp
Task<Page<ModelizationSuggestion>> ListSuggestionsAsync(int pageSize = 100, CancellationToken ct = default)
```

Returns one page of modelization suggestions.

### `GetSuggestionAsync`

```csharp
Task<ModelizationSuggestion> GetSuggestionAsync(string uuid, CancellationToken ct = default)
```

Fetches one suggestion by UUID.

### `SuggestAttributeAsync`

```csharp
Task<string> SuggestAttributeAsync(string requestJson, CancellationToken ct = default)
```

Submits an attribute modelization suggestion (raw JSON body per the API reference).

### `ApproveSuggestionAsync`

```csharp
Task<string> ApproveSuggestionAsync(string uuid, string? overridesJson = null, CancellationToken ct = default)
```

Approves a suggestion, optionally overriding attribute properties (raw JSON).

### `DeclineSuggestionAsync`

```csharp
Task DeclineSuggestionAsync(string uuid, CancellationToken ct = default)
```

Declines a suggestion.

