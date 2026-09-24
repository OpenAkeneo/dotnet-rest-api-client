**Resource notes:**
- Categories are not deletable via the API. New categories need an existing `Parent` code.
- `MediaFiles.UploadAsync` requires `MediaTarget.Category(code, attributeCode, channel, locale)`
  and the enriched-categories feature (template with attributes) on the tenant.
- `this[code].GetAsync(withPosition, withEnrichedAttributes)` — the enrichments are opt-in
  query flags on reads (also on `CategoryQuery` for listings).
