**Resource notes:**
- Inherently batch: `ListAsync` returns everything (the endpoint is not paginated) and
  `UpsertManyAsync` is the only write — inspect the returned `BulkResult` per item; the
  endpoint does not throw for individual rejections.
- A custom unit needs `ConvertFromStandard` operations relative to the family's
  `StandardUnitCode`.
