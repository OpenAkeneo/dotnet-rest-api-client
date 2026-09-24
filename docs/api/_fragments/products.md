**Resource notes:**
- Two addresses for the same entities: **UUID** (`client.Products[uuid]`, modern, `ProductUuid`
  payloads) and **SKU** (`client.Products.BySku("sku")`, legacy, `ProductIdentifier` payloads).
  Pick one consistently. `UpsertAsync`/`CreateAsync`/`UpsertManyAsync` are overloaded for both.
- `Products.Models` is the variant-tree world: models are interior nodes (distinct
  `ProductModel` type), products are leaves. Navigate with `Models[code].Variants` /
  `.SubModels` and `Products[uuid].GetParentModelAsync()`.
- Live server fact: the API's `parent` product filter matches the **whole model tree**, so
  `Models[root].Variants` yields the leaf products even when their direct parent is a
  sub-model (two-level trees).
- `StreamAsync` uses `search_after` internally (no 10k ceiling). `ListAsync` page-number
  pagination is capped at 10 000 items by Akeneo.
- `Enabled` is `bool?`: `null` = server default (**enabled**). See llms.txt pattern 7.
- `CreateAsync(new ProductUuid())` with `Uuid = null` lets the server generate the UUID
  (resolved from the 201 Location header). `UpsertAsync` requires the key to be set.
- `MediaFiles.UploadAsync` requires `MediaTarget.Product(...)` or
  `MediaTarget.ProductModel(...)` — the API rejects uploads without a link target. Returns the
  media-file code; verify the link via `GetValue(attribute)` on the refreshed product.
- Drafts/proposals (`GetDraftAsync`, `SubmitProposalAsync`) need the Enterprise workflow
  feature; expect 4xx on unlicensed tenants (`Capabilities.HasAsync(Feature.Workflows)`).
- Server-managed (returned on reads, omit from writes): `Created`, `Updated`, `QualityScores`,
  `Completenesses` on products; `AttributeType` and `LinkedData` on `ProductValue`.
