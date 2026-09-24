# Changelog

All notable changes to `OpenAkeneo.RestApiClient`. Format loosely follows
[Keep a Changelog](https://keepachangelog.com/); the project is in beta (0.x), so breaking
changes are batched into minor versions and listed explicitly.

## [0.10.0] — 2026-09-24

Transition release for the resource-oriented redesign: the new `AkeneoClient` facade is the
primary surface, and every flat `AkeneoContext` method now delegates into the facade
(behaviour and request wire format unchanged). **For this release the flat surface ships
side by side with the facade, not `[Obsolete]`** — it gets one full release cycle of
real-world use before any migration nudge appears; `[Obsolete]` annotations are planned for
a later version once the facade has been proven out. See `docs/api/migration.md` for the
complete flat→facade map (all 229 methods).

### Added

- **`AkeneoClient`** — the resource-oriented facade. Navigate by domain concept
  (`client.Products[uuid]`, `client.Products.BySku("sku")`, `client.Products.Models[code].Variants`,
  `client.Attributes["color"].Options["red"]`, `client.ReferenceEntities["brand"].Records["nike"]`,
  `client.AssetFamilies["packshots"].Assets`, …) with a uniform verb grammar:
  `GetAsync` / `GetOrDefaultAsync` (null on 404) / `ListAsync` / `StreamAsync` / `UpsertAsync` /
  `UpsertManyAsync` / `CreateAsync` / `DeleteAsync`.
- **`Page<T>`** — self-continuing pages (`HasNext`/`GetNextAsync`; `TotalCount` with
  `WithCount = true`), backed by ONE internal paginator for both page-number and
  `search_after` strategies (with runaway-loop guards).
- **Typed query records** (`ProductQuery`, `AttributeQuery`, `CategoryQuery`, `RecordQuery`,
  `AssetQuery`, `RuleQuery`, …) covering every spec query parameter, replacing positional
  parameter lists.
- **Typed values**: `Value` builders (`Text`/`Boolean`/`Number`/`Date`/`Option(s)`/`Metric`/
  `Prices`/`MediaCode`/`Assets`/`Raw`), `SetValue`/`GetValue`/`GetString` on products and
  models (`IHasProductValues`), and safe `TryAs*` readers (`TryAsMetric`, `TryAsPrices`, …)
  that return `false` on shape mismatch instead of throwing.
- **`BulkResult`** — typed bulk outcome (`AllSucceeded`, `Failures`) returned by every
  `UpsertManyAsync`; NDJSON and JSON-array batch formats handled per resource, chunked at 100
  with absolute line renumbering.
- **`MediaTarget`** (`Product`/`ProductModel`/`Category`) — typed media-upload link targets with
  call-site kind validation, replacing raw JSON string parts; stream upload overloads buffer
  internally so the retry policy stays safe.
- **`CapabilitiesResource`** — `client.Capabilities.HasAsync(Feature.X)` cached feature probes
  (Rules Engine, Reference Entities, Asset Manager, Workflows, Catalogs for Apps, UI
  Extensions, Data Architect).
- **Named connections**: `AddAkeneoClient(name, settings/IConfiguration)` +
  `IAkeneoClientFactory.Get(name)` for multi-tenant setups; the existing
  `AddAkeneoClient(settings)` overload also registers the `"default"` `AkeneoClient` sharing
  the same token cache.
- **`AkeneoContext.Client`** — bridge property exposing the facade over the same connection so
  call sites can migrate incrementally.
- `AkeneoAsyncEnumerableExtensions` (`ToListAsync`/`CountAsync`/`FirstOrDefaultAsync`) so
  materialising a stream needs no extra package.

### Changed

- **All 229 flat `AkeneoContext` methods** now delegate to the facade internally (behaviour
  and request wire format unchanged — verified by the pre-existing unit suite passing without
  modification). They are **not** marked `[Obsolete]` in this release — see above — so no new
  compiler warnings appear for existing callers. New capabilities still land on `AkeneoClient`
  only. `AkeneoContext` itself, its constructors, `Service`, and the `Client` bridge are
  unaffected either way.

### Fixed

- **Server-computed, response-only fields (`_links`, `created`, `updated`) are no longer
  re-serialized on write.** `Links` (via `HalItemInheritance`/`HalBaseInheritance`) and the
  `Created`/`Updated` timestamps on `ProductBase`, `ProductModel`, `Asset`, `Category`, and
  `ReferenceEntityRecord` previously used `JsonIgnoreCondition.WhenWritingNull`, which only
  omits a `null` value. Since every real GET response populates these fields, the idiomatic
  fetch → mutate → save round trip silently re-sent them on PATCH/POST, and Akeneo's write
  schemas reject them — producing `422 UnprocessableEntity` ("invalid format" / "does not
  exist") on nearly every `CreateOrUpdate*`/`UpsertAsync` call that followed a `Get*`. These
  fields still deserialize normally on read; they are now simply never emitted on write,
  regardless of value. Affects both the flat `AkeneoContext` surface and the `AkeneoClient`
  facade, since both serialize through the same model layer.
- `AttributeValue.TryAsMetric`/`TryAsPrices` no longer throw `JsonException` when the
  underlying value data has a different shape (e.g. string data on a metric read) — they now
  return `false` per their contract.
- **Walking a listing to its end no longer fails at Akeneo's 10 000-item ceiling.** Akeneo
  rejects any page-number request whose `page * limit` exceeds 10 000 with a
  `422 UnprocessableEntity` directing the caller to `search_after`. Continuing a listing via
  `Page<T>.GetNextAsync()` therefore hit that wall on page 101 at the default limit of 100 —
  through no fault of the caller, since `ListAsync` selects page-number pagination and there
  was no way to avoid the failure short of knowing about the cap and choosing a streaming
  method up front. The shared paginator now hands the walk over to keyset pagination when the
  next page would cross the ceiling, seeded from the cursor Akeneo already puts on the `next`
  link, and keeps advancing by cursor from there; where the `next` link carries no cursor it
  stops cleanly instead of issuing a request that would fail. The ceiling counts items rather
  than pages, so the handover lands at page 200 when `PageSize` is 50. Streaming methods were
  already unaffected — they use `search_after` from the first request.
- **Requesting an explicit page past the ceiling now fails locally.** `page`/`limit`
  combinations addressing an item beyond 10 000 throw `ArgumentOutOfRangeException` naming the
  limit and pointing at streaming, instead of spending a round trip to return an opaque 422.
- **The raw `Dictionary<string, string>` list overloads carry the ceiling guard too.** All 23
  of them pass caller-supplied query parameters straight through to the URL, so a hand-written
  `["page"] = "101"` still reached Akeneo as a 422 while the typed overloads were protected.
  They now validate first, and skip the check for keyset queries (`search_after` /
  `pagination_type=search_after`), which have no ceiling.
- **Docs: `migration.md` is no longer emptied by a docs rebuild.** The page's replacement
  column is generated from `[Obsolete]` messages, which the flat surface deliberately does not
  carry in this release — so regeneration produced an empty page, wiping the 257-row map and
  the matching index line in `llms.txt`. DocGen now preserves the committed page when it has
  nothing to generate from. The generated prose also no longer describes the flat surface as
  `[Obsolete]` or "removed in 1.0", which contradicted this release's decision to keep it
  supported but frozen.

### Docs

- LLM docs (`llms.txt` + `docs/api/*.md`) regenerated from the facade surface: one page per
  resource plus core/transport pages and the generated `docs/api/migration.md`. README rewritten
  around `AkeneoClient`.

### Tests

- **The permissions sandbox tests no longer send a login where a UUID is required.** Both
  passed the literal `"admin"`, while the endpoints take a user UUID (the spec declares the
  path parameter as `format: uuid`). Tenants answering that with a 404 made the tests skip and
  look green; a tenant that faults with a 500 instead made them fail. The user UUID now comes
  from optional configuration (`AkeneoSettings:TestUserUuid`) and the tests skip with an
  actionable message when it is absent — the API exposes no users endpoint, so one cannot be
  discovered at runtime. The client itself was correct and is unchanged.

## [0.9.1] — 2026-07-05

### Fixed

- **`ExtractLastPathSegment` now resolves server-generated codes/UUIDs identically on all
  platforms.** A `Location` value given as a leading-slash path (e.g.
  `/api/rest/v1/products-uuid/gen%204?x=1`) parses as a relative URI on Windows but as an
  absolute `file:` URI on Linux/macOS, so the query string was left attached and `%`-escapes
  were not decoded on non-Windows hosts — the returned code came back as `gen%204?x=1` instead
  of `gen 4`. The helper now only reads `Uri.AbsolutePath` for genuine `http`/`https` URLs and
  strips the query/fragment and unescapes the segment itself, so upload/create operations that
  read the code from the `Location` header behave the same everywhere. (Fixes the 0.9.0 CI
  failure on the Ubuntu and macOS runners.)

## [0.9.0] — 2026-07-04

Spec-complete major revision: every operation in the Akeneo REST API specification is now
reachable through a typed method, verified by 220 unit tests (net8.0 + net9.0) and a live
sandbox suite covering every operation the test tenant licenses.

### Breaking changes

- **`ProductBase.Enabled` is now `bool?`.** Leaving it `null` omits the field so the server
  default applies (**enabled**). Previously the non-nullable `bool` silently sent
  `"enabled": false` for any product whose caller never set it. Set `false` explicitly to
  disable.
- **`UploadProductMediaFileAsync`** now actually sends the API-required `product` /
  `product_model` multipart part (new optional `productModelJson` parameter; passing both
  throws). Previously the `productJson` argument was silently ignored and the upload could not
  link to a product.
- **`UploadCategoryMediaFileAsync`** gained a required `categoryJson` parameter (the API
  requires the `category` part; the old signature could never succeed).
- **Token failures now throw `AkeneoApiException`** (with the token endpoint URL, status code
  and body) instead of `UnauthorizedAccessException`.
- **`AkeneoContext` implements `IDisposable`** and disposes the `HttpClient` it creates via the
  settings constructor (caller-supplied services are untouched).
- **Parameter renames** (source-breaking for named arguments only):
  `GetAttributeGroupAsync(code)`, `GetAssociationTypeAsync(code)`.
- **`IAkeneoRestApiService` gained members** (implementers must add them):
  `HttpPostWithLocationAsync`, `HttpPatchAsync(url, content, contentType, ct)`,
  `HttpGetStreamAsync`, `HttpPostMultipartForBodyAsync`, and an `extraParts` parameter on
  `HttpPostMultipartAsync`.

### Added

- **Bulk create-or-update for all 13 batchable resources** (`BulkCreateOrUpdate…Async`):
  products (both keys), product models, families, family variants, attributes, attribute
  options, attribute groups, association types, channels, categories, reference-entity records,
  assets. One HTTP call per 100 items (auto-chunked), typed per-item `BulkItemResult`
  (`Succeeded`, `StatusCode`, `Message`, `Errors`).
- **Rule definitions domain** (Rules Engine): stream/list/get + `CreateOrReplaceRuleDefinitionAsync`.
- **Workflow write operations**: `StartWorkflowExecutionsAsync` (typed
  `WorkflowExecutionRequest.ForProduct/ForProductModel`), `CompleteWorkflowTaskAsync`,
  `ApproveWorkflowTaskAsync`, `RejectWorkflowTaskAsync`.
- **UI-extension write operations**: `CreateExtensionAsync`, `UpdateExtensionAsync`,
  `DeleteExtensionAsync`, `UpdateExtensionWithFileAsync` (+ `Extension.Uuid` property).
- **Modelization actions**: `SuggestModelizationAttributeAsync`,
  `ApproveModelizationSuggestionAsync`, `DeclineModelizationSuggestionAsync`.
- **Cross-entity reference records**: `GetAllReferenceEntityRecordListAsync`,
  `StreamAllReferenceEntityRecordsAsync` (note: this endpoint is search-index backed and
  eventually consistent).
- `DeleteAssetAsync`, `StreamAssetFamiliesAsync`.
- **Streaming media downloads**: `Download{Product,Asset,ReferenceEntity,Category}MediaFileStreamAsync`
  (unbuffered; dispose the stream to release the response).
- **Shared token cache** (`AkeneoTokenCache`): `AddAkeneoClient` registrations now share one
  OAuth token across all resolved instances instead of fetching per resolution.
- **LLM-facing documentation** generated from the compiled surface: `llms.txt` + `docs/api/*.md`
  (shipped in the package and on GitHub), generator `tools/DocGen`, CI staleness check, and
  `release.ps1` release-gate script.
- `AssetAttribute.ValuePerChannel` (model gap; the property existed in the API but not the model).

### Fixed

- **Create-POST methods returned an error on success** for categories, attributes, attribute
  options, attribute groups, families, family variants, channels and association types: the API
  returns 201 with an empty body, which the client tried to deserialize. All now POST-then-GET.
- **Product/product-model streamers no longer stop at 10 000 items** — they use
  `search_after` keyset pagination instead of page numbers.
- **Retries are verb-aware**: POST is only retried on 429/408 (where the server provably did not
  process the request), so non-idempotent operations are never replayed after ambiguous
  failures. GET/PUT/DELETE/PATCH keep full transient retry.
- `CreateProductUuidAsync` resolves a server-generated UUID from the `Location` header instead
  of failing when `Uuid` is null.
- `DownloadAssetMediaFileAsync` no longer percent-encodes the `/` separators inside media-file
  codes (downloads 404ed for codes with path segments).
- Concurrent 401s now trigger a single token refresh instead of one per caller; token-file
  persistence failures no longer fail the API call; corrupt/expired token files fall back to a
  fresh fetch.
- `ProductValue.GetStringData()` is culture-invariant (`12.5` no longer becomes `"12,5"` on
  European locales); the `bool?` converter accepts JSON numbers `0`/`1`.
- Single-pass HAL deserialization (list/stream responses were parsed twice).
- Catalogs domain aligned with the shared validation/pagination conventions.

## [0.8.3] — 2026-06

- Media-file uploads return the correct file code by reading the `asset-media-file-code` /
  `Location` response headers (Akeneo returns 201 with no body); throws instead of returning an
  empty code when none is resolvable.
- `ReferenceEntityAttribute`: added `reference_data_name` and `asset_family_identifier` mappings.

*(Earlier 0.x history predates this changelog; see git log.)*
