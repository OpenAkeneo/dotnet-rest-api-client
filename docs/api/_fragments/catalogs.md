**Resource notes:**
- "Catalogs for Apps" — requires an app token with the feature; classic connection tokens get
  403/404 on every endpoint here (`Capabilities.HasAsync(Feature.CatalogsForApps)`).
- Catalog product listings (`this[id].Products`) paginate by `search_after` only.
- `this[id].Mapped.*RawAsync` return **raw JSON strings** (the shape depends on the catalog's
  mapping schema, so no typed model exists); the mapping schema itself lives under
  `this[id].MappingSchema`.
