# MeasurementFamilies — OpenAkeneo.RestApiClient

The `client.MeasurementFamilies` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

**Resource notes:**
- Inherently batch: `ListAsync` returns everything (the endpoint is not paginated) and
  `UpsertManyAsync` is the only write — inspect the returned `BulkResult` per item; the
  endpoint does not throw for individual rejections.
- A custom unit needs `ConvertFromStandard` operations relative to the family's
  `StandardUnitCode`.

## `MeasurementFamiliesResource`

Measurement families (inherently batch: list all, upsert many).

### `ListAsync`

```csharp
Task<List<MeasurementFamily>> ListAsync(CancellationToken ct = default)
```

Returns all measurement families (the endpoint is not paginated).

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<MeasurementFamily> families, CancellationToken ct = default)
```

Creates or updates measurement families. Inspect the per-item results — the endpoint reports per-family statuses and does not throw for individual rejections.

