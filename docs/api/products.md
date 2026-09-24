# Products — OpenAkeneo.RestApiClient

The `client.Products` resource: reach entities through handles/indexers and call the verbs on them.
All async methods accept an optional trailing `CancellationToken ct` and throw
`AkeneoApiException` on non-success responses. Generated from the compiled v0.10.0 surface — do not edit by hand.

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

## `ProductsResource`

The single entry point for the product world: sellable items addressed by UUID (`this[Guid]`) or legacy SKU (`BySku`) — two addresses for the same entities — plus `Models` (the variant-tree interior nodes, a distinct type) and `MediaFiles` (product media).

- `ProductModelsResource Models` — Product models and the variant tree (`Models[code].Variants` / `.SubModels`).
- `ProductMediaFilesResource MediaFiles` — Product media files: metadata, download (bytes or stream), listing.
- `ProductHandle this[Guid uuid]` — A handle on one product by its UUID.

### `BySku`

```csharp
SkuProductHandle BySku(string sku)
```

A handle on one product by its legacy SKU/identifier — the same entities as `this[Guid]`, addressed differently.

### `ListAsync`

```csharp
Task<Page<ProductUuid>> ListAsync(ProductQuery? query = null, CancellationToken ct = default)
```

Returns one page of products; continue with `GetNextAsync`. Walking the whole listing this way is safe on catalogs of any size: at Akeneo's 10 000-item page-pagination ceiling the continuation switches to `search_after` on its own, so callers never have to pick a pagination type.

- `query` — Query options; `null` for defaults.

### `StreamAsync`

```csharp
IAsyncEnumerable<ProductUuid> StreamAsync(ProductQuery? query = null, CancellationToken ct = default)
```

Streams all matching products lazily across all pages. Uses `search_after` keyset pagination — not subject to Akeneo's 10 000-item page-pagination limit.

- `query` — Query options; `null` for defaults.

### `SearchAsync`

```csharp
Task<Page<ProductUuid>> SearchAsync(string searchBody, CancellationToken ct = default)
```

Searches products with a POST body (for filter payloads too large for a query string).

- `searchBody` — JSON search payload as defined by the Akeneo API.

Returns: The matching page (this endpoint does not expose typed continuation).

### `UpsertAsync`

```csharp
Task<ProductUuid> UpsertAsync(ProductUuid product, CancellationToken ct = default)
```

Creates or updates one product (PATCH-merge), then returns the refreshed entity.

- `product` — The product; `Uuid` must be set.

### `UpsertAsync`

```csharp
Task<ProductIdentifier> UpsertAsync(ProductIdentifier product, CancellationToken ct = default)
```

Creates or updates one SKU-keyed product (PATCH-merge), then returns the refreshed entity.

- `product` — The product; `Identifier` must be set.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<ProductUuid> products, CancellationToken ct = default)
```

Creates or updates many products in one HTTP call per 100 items. Inspect the per-item results — bulk calls do not throw for individual rejections.

- `products` — The products to upsert.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<ProductIdentifier> products, CancellationToken ct = default)
```

Creates or updates many SKU-keyed products in one HTTP call per 100 items.

- `products` — The products to upsert.

### `CreateAsync`

```csharp
Task<ProductUuid> CreateAsync(ProductUuid product, CancellationToken ct = default)
```

Creates a new product via POST. Leave `Uuid``null` to let the server generate it (resolved from the 201 `Location` header).

- `product` — The product to create.

### `CreateAsync`

```csharp
Task<ProductIdentifier> CreateAsync(ProductIdentifier product, CancellationToken ct = default)
```

Creates a new SKU-keyed product via POST (fails with 422 if it already exists).

- `product` — The product to create; `Identifier` must be set.

## `ProductModelsResource`

Product models — the interior nodes of the variant tree (they hold values shared by their variant products). A distinct type from products (different schema); reached via `client.Products.Models`.

- `ProductModelHandle this[string code]` — A handle on one product model by its code.

### `ListAsync`

```csharp
Task<Page<ProductModel>> ListAsync(ProductQuery? query = null, CancellationToken ct = default)
```

Returns one page of product models; continue with `GetNextAsync`. Walking the whole listing this way is safe at any size: at Akeneo's 10 000-item page-pagination ceiling the continuation switches to `search_after` on its own.

- `query` — Query options; `null` for defaults. (Product-only options such as `WithCompletenesses` are ignored by this endpoint.)

### `StreamAsync`

```csharp
IAsyncEnumerable<ProductModel> StreamAsync(ProductQuery? query = null, CancellationToken ct = default)
```

Streams all matching product models lazily via `search_after` keyset pagination (no 10k page ceiling).

- `query` — Query options; `null` for defaults.

### `UpsertAsync`

```csharp
Task<ProductModel> UpsertAsync(ProductModel productModel, CancellationToken ct = default)
```

Creates or updates one product model (PATCH-merge), then returns the refreshed entity.

- `productModel` — The model; `Code` must be set.

### `UpsertManyAsync`

```csharp
Task<BulkResult> UpsertManyAsync(IEnumerable<ProductModel> productModels, CancellationToken ct = default)
```

Creates or updates many product models in one HTTP call per 100 items.

- `productModels` — The models to upsert.

### `CreateAsync`

```csharp
Task<ProductModel> CreateAsync(ProductModel productModel, CancellationToken ct = default)
```

Creates a new product model via POST (fails with 422 if it already exists).

- `productModel` — The model to create; `Code` must be set.

## `ProductMediaFilesResource`

Product media files (`/media-files`): metadata, listing, downloads (streaming or buffered), and uploads. Uploads require a typed `MediaTarget` — the API links the file to a product or product-model attribute value in the same call.

- `ProductMediaFileHandle this[string code]` — A handle on one media file by its code (codes contain `/` segments — pass them whole).

### `UploadAsync`

```csharp
Task<string> UploadAsync(byte[] content, string fileName, string contentType, MediaTarget target, CancellationToken ct = default)
```

Uploads a media file and links it to the attribute value described by `target` (`Product` or `ProductModel` — required by the API).

Returns: The created media-file code.

### `UploadAsync`

```csharp
Task<string> UploadAsync(Stream content, string fileName, string contentType, MediaTarget target, CancellationToken ct = default)
```

Uploads a media file from a stream (buffered internally so retries stay safe) and links it to `target`.

Returns: The created media-file code.

### `ListAsync`

```csharp
Task<Page<ProductMediaFile>> ListAsync(MediaFileQuery? query = null, CancellationToken ct = default)
```

Returns one page of media files; continue with `GetNextAsync`.

- `query` — Query options; `null` for defaults.

### `StreamAsync`

```csharp
IAsyncEnumerable<ProductMediaFile> StreamAsync(MediaFileQuery? query = null, CancellationToken ct = default)
```

Streams all media files lazily across all pages.

- `query` — Query options; `null` for defaults.

## `ProductHandle`

A UUID-addressed product: get, delete, drafts/proposals, and variant-tree navigation.

### `GetAsync`

```csharp
Task<ProductUuid> GetAsync(CancellationToken ct = default)
```

Fetches the product; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<ProductUuid> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the product, or `null` when it does not exist.

### `DeleteAsync`

```csharp
Task DeleteAsync(CancellationToken ct = default)
```

Deletes the product.

### `GetDraftAsync`

```csharp
Task<ProductUuid> GetDraftAsync(CancellationToken ct = default)
```

Fetches the current draft (Enterprise workflow feature).

### `SubmitProposalAsync`

```csharp
Task SubmitProposalAsync(CancellationToken ct = default)
```

Submits the draft for approval (Enterprise workflow feature).

### `GetParentModelAsync`

```csharp
Task<ProductModel> GetParentModelAsync(CancellationToken ct = default)
```

Fetches the parent product model when this product is a variant (`Parent` set); `null` for simple products.

## `SkuProductHandle`

A SKU/identifier-addressed product — the same entities as `ProductHandle`, addressed by the legacy key.

### `GetAsync`

```csharp
Task<ProductIdentifier> GetAsync(CancellationToken ct = default)
```

Fetches the product; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<ProductIdentifier> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the product, or `null` when it does not exist.

### `DeleteAsync`

```csharp
Task DeleteAsync(CancellationToken ct = default)
```

Deletes the product.

### `GetDraftAsync`

```csharp
Task<ProductIdentifier> GetDraftAsync(CancellationToken ct = default)
```

Fetches the current draft (Enterprise workflow feature).

### `SubmitProposalAsync`

```csharp
Task SubmitProposalAsync(CancellationToken ct = default)
```

Submits the draft for approval (Enterprise workflow feature).

### `GetParentModelAsync`

```csharp
Task<ProductModel> GetParentModelAsync(CancellationToken ct = default)
```

Fetches the parent product model when this product is a variant; `null` for simple products.

## `ProductModelHandle`

A product model by code, with variant-tree navigation.

- `VariantsAccessor Variants` — The variant products under this model (server-side `parent` filter). Live-observed: for a root model with sub-models the API matches across the whole tree, so this yields the leaf products even when their direct parent is a sub-model.
- `SubModelsAccessor SubModels` — The child models whose `parent` is this model (two-level variation trees).

### `GetAsync`

```csharp
Task<ProductModel> GetAsync(CancellationToken ct = default)
```

Fetches the product model; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<ProductModel> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the product model, or `null` when it does not exist.

### `DeleteAsync`

```csharp
Task DeleteAsync(CancellationToken ct = default)
```

Deletes the product model.

### `GetDraftAsync`

```csharp
Task<ProductModel> GetDraftAsync(CancellationToken ct = default)
```

Fetches the current draft (Enterprise workflow feature).

### `SubmitProposalAsync`

```csharp
Task SubmitProposalAsync(CancellationToken ct = default)
```

Submits the draft for approval (Enterprise workflow feature).

## `ProductMediaFileHandle`

One product media file: metadata and content download.

### `GetAsync`

```csharp
Task<ProductMediaFile> GetAsync(CancellationToken ct = default)
```

Fetches the media file metadata; throws `AkeneoApiException` (incl. 404).

### `GetOrDefaultAsync`

```csharp
Task<ProductMediaFile> GetOrDefaultAsync(CancellationToken ct = default)
```

Fetches the media file metadata, or `null` when it does not exist.

### `DownloadAsync`

```csharp
Task<byte[]> DownloadAsync(CancellationToken ct = default)
```

Downloads the file content fully buffered into a byte array.

### `OpenReadAsync`

```csharp
Task<Stream> OpenReadAsync(CancellationToken ct = default)
```

Opens the file content as an unbuffered stream (for large files). Dispose the stream to release the HTTP response.

## `VariantsAccessor`

Streams/lists the variant products of one product model. The API's `parent` filter matches the full model tree, so a root model yields all its leaf products.

### `StreamAsync`

```csharp
IAsyncEnumerable<ProductUuid> StreamAsync(CancellationToken ct = default)
```

Streams all variant products of the model.

### `ListAsync`

```csharp
Task<Page<ProductUuid>> ListAsync(int pageSize = 100, CancellationToken ct = default)
```

Returns one page of variant products.

## `SubModelsAccessor`

Streams/lists the child models of one product model (two-level variation).

### `StreamAsync`

```csharp
IAsyncEnumerable<ProductModel> StreamAsync(CancellationToken ct = default)
```

Streams all child models of the model.

### `ListAsync`

```csharp
Task<Page<ProductModel>> ListAsync(int pageSize = 100, CancellationToken ct = default)
```

Returns one page of child models.

