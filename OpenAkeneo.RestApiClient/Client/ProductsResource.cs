using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// The single entry point for the product world: sellable items addressed by UUID
    /// (<c>this[Guid]</c>) or legacy SKU (<see cref="BySku"/>) — two addresses for the same
    /// entities — plus <see cref="Models"/> (the variant-tree interior nodes, a distinct type)
    /// and <see cref="MediaFiles"/> (product media).
    /// </summary>
    public sealed class ProductsResource
    {
        private const string UuidPath = "/api/rest/v1/products-uuid";
        private const string SkuPath = "/api/rest/v1/products";

        private readonly AkeneoClient _client;

        internal ProductsResource(AkeneoClient client)
        {
            _client = client;
            Models = new ProductModelsResource(client);
            MediaFiles = new ProductMediaFilesResource(client);
        }

        /// <summary>Product models and the variant tree (<c>Models[code].Variants</c> / <c>.SubModels</c>).</summary>
        public ProductModelsResource Models { get; }

        /// <summary>Product media files: metadata, download (bytes or stream), listing.</summary>
        public ProductMediaFilesResource MediaFiles { get; }

        /// <summary>A handle on one product by its UUID.</summary>
        public ProductHandle this[Guid uuid] => new(_client, uuid);

        /// <summary>A handle on one product by its legacy SKU/identifier — the same entities as <c>this[Guid]</c>, addressed differently.</summary>
        public SkuProductHandle BySku(string sku)
        {
            ArgumentException.ThrowIfNullOrEmpty(sku);
            return new SkuProductHandle(_client, sku);
        }

        /// <summary>
        /// Returns one page of products; continue with <see cref="Page{T}.GetNextAsync"/>.
        /// Walking the whole listing this way is safe on catalogs of any size: at Akeneo's
        /// 10 000-item page-pagination ceiling the continuation switches to <c>search_after</c>
        /// on its own, so callers never have to pick a pagination type.
        /// </summary>
        /// <param name="query">Query options; <c>null</c> for defaults.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task<Page<ProductUuid>> ListAsync(ProductQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ProductQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<ProductUuid>(_client.Service, UuidPath, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>
        /// Streams all matching products lazily across all pages. Uses <c>search_after</c>
        /// keyset pagination — not subject to Akeneo's 10 000-item page-pagination limit.
        /// </summary>
        /// <param name="query">Query options; <c>null</c> for defaults.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<ProductUuid> StreamAsync(ProductQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ProductQuery()).ToParameters();
            parameters["pagination_type"] = "search_after";
            return FacadePlumbing.StreamAsync<ProductUuid>(_client.Service, UuidPath, parameters, PaginationStrategy.SearchAfter, ct);
        }

        /// <summary>Searches products with a POST body (for filter payloads too large for a query string).</summary>
        /// <param name="searchBody">JSON search payload as defined by the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching page (this endpoint does not expose typed continuation).</returns>
        public async Task<Page<ProductUuid>> SearchAsync(string searchBody, CancellationToken ct = default)
        {
            const string url = UuidPath + "/search";
            var response = await _client.Service.HttpPostAsync(url, searchBody, ct).ConfigureAwait(false);
            var envelope = AkeneoContextHelpers.DeserializeOrThrow<HalResponse<ProductUuid>>(response, url);
            return new Page<ProductUuid>(envelope.Embedded?.Items ?? new List<ProductUuid>(), null, null);
        }

        /// <summary>Creates or updates one product (PATCH-merge), then returns the refreshed entity.</summary>
        /// <param name="product">The product; <see cref="ProductUuid.Uuid"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task<ProductUuid> UpsertAsync(ProductUuid product, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(product);
            ArgumentException.ThrowIfNullOrEmpty(product.Uuid);
            var url = $"{UuidPath}/{Uri.EscapeDataString(product.Uuid)}";
            var body = JsonSerializer.Serialize(product);
            return FacadePlumbing.UpsertAsync(_client.Service, url, body,
                ct2 => FacadePlumbing.GetAsync<ProductUuid>(_client.Service, url, ct2), ct);
        }

        /// <summary>Creates or updates one SKU-keyed product (PATCH-merge), then returns the refreshed entity.</summary>
        /// <param name="product">The product; <see cref="ProductIdentifier.Identifier"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task<ProductIdentifier> UpsertAsync(ProductIdentifier product, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(product);
            ArgumentException.ThrowIfNullOrEmpty(product.Identifier);
            var url = $"{SkuPath}/{Uri.EscapeDataString(product.Identifier)}";
            var body = JsonSerializer.Serialize(product);
            return FacadePlumbing.UpsertAsync(_client.Service, url, body,
                ct2 => FacadePlumbing.GetAsync<ProductIdentifier>(_client.Service, url, ct2), ct);
        }

        /// <summary>Creates or updates many products in one HTTP call per 100 items. Inspect the per-item results — bulk calls do not throw for individual rejections.</summary>
        /// <param name="products">The products to upsert.</param>
        /// <param name="ct">Cancellation token.</param>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<ProductUuid> products, CancellationToken ct = default)
            => new(await BulkOperations.UpsertNdjsonAsync(_client.Service, UuidPath, products, ct).ConfigureAwait(false));

        /// <summary>Creates or updates many SKU-keyed products in one HTTP call per 100 items.</summary>
        /// <param name="products">The products to upsert.</param>
        /// <param name="ct">Cancellation token.</param>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<ProductIdentifier> products, CancellationToken ct = default)
            => new(await BulkOperations.UpsertNdjsonAsync(_client.Service, SkuPath, products, ct).ConfigureAwait(false));

        /// <summary>
        /// Creates a new product via POST. Leave <see cref="ProductUuid.Uuid"/> <c>null</c> to let
        /// the server generate it (resolved from the 201 <c>Location</c> header).
        /// </summary>
        /// <param name="product">The product to create.</param>
        /// <param name="ct">Cancellation token.</param>
        public async Task<ProductUuid> CreateAsync(ProductUuid product, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(product);
            var body = JsonSerializer.Serialize(product);
            var (status, _, location) = await _client.Service.HttpPostWithLocationAsync(UuidPath, body, ct).ConfigureAwait(false);

            var uuid = product.Uuid ?? AkeneoContextHelpers.ExtractLastPathSegment(location)
                ?? throw new AkeneoApiException(UuidPath, "POST", status,
                    "Product was created without a client-side UUID, but the response carried no Location header to resolve the generated UUID from.");

            return await FacadePlumbing.GetAsync<ProductUuid>(_client.Service, $"{UuidPath}/{Uri.EscapeDataString(uuid)}", ct).ConfigureAwait(false);
        }

        /// <summary>Creates a new SKU-keyed product via POST (fails with 422 if it already exists).</summary>
        /// <param name="product">The product to create; <see cref="ProductIdentifier.Identifier"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        public async Task<ProductIdentifier> CreateAsync(ProductIdentifier product, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(product);
            ArgumentException.ThrowIfNullOrEmpty(product.Identifier);
            var body = JsonSerializer.Serialize(product);
            await _client.Service.HttpPostAsync(SkuPath, body, ct).ConfigureAwait(false);
            return await FacadePlumbing.GetAsync<ProductIdentifier>(_client.Service, $"{SkuPath}/{Uri.EscapeDataString(product.Identifier)}", ct).ConfigureAwait(false);
        }
    }

    /// <summary>A UUID-addressed product: get, delete, drafts/proposals, and variant-tree navigation.</summary>
    public readonly struct ProductHandle
    {
        private readonly AkeneoClient _client;
        private readonly Guid _uuid;

        internal ProductHandle(AkeneoClient client, Guid uuid)
        {
            _client = client;
            _uuid = uuid;
        }

        private string Url => $"/api/rest/v1/products-uuid/{_uuid:D}";

        /// <summary>Fetches the product; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<ProductUuid> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ProductUuid>(_client.Service, Url, ct);

        /// <summary>Fetches the product, or <c>null</c> when it does not exist.</summary>
        public Task<ProductUuid?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<ProductUuid>(_client.Service, Url, ct);

        /// <summary>Deletes the product.</summary>
        public Task DeleteAsync(CancellationToken ct = default)
            => FacadePlumbing.DeleteAsync(_client.Service, Url, ct);

        /// <summary>Fetches the current draft (Enterprise workflow feature).</summary>
        public Task<ProductUuid> GetDraftAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ProductUuid>(_client.Service, Url + "/draft", ct);

        /// <summary>Submits the draft for approval (Enterprise workflow feature).</summary>
        public Task SubmitProposalAsync(CancellationToken ct = default)
            => _client.Service.HttpPostAsync(Url + "/proposal", null, (Dictionary<string, string>?)null, ct);

        /// <summary>
        /// Fetches the parent product model when this product is a variant
        /// (<see cref="ProductBase.Parent"/> set); <c>null</c> for simple products.
        /// </summary>
        public async Task<ProductModel?> GetParentModelAsync(CancellationToken ct = default)
        {
            var product = await GetAsync(ct).ConfigureAwait(false);
            if (string.IsNullOrEmpty(product.Parent))
                return null;
            return await _client.Products.Models[product.Parent].GetAsync(ct).ConfigureAwait(false);
        }
    }

    /// <summary>A SKU/identifier-addressed product — the same entities as <see cref="ProductHandle"/>, addressed by the legacy key.</summary>
    public readonly struct SkuProductHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _sku;

        internal SkuProductHandle(AkeneoClient client, string sku)
        {
            _client = client;
            _sku = sku;
        }

        private string Url => $"/api/rest/v1/products/{Uri.EscapeDataString(_sku)}";

        /// <summary>Fetches the product; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<ProductIdentifier> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ProductIdentifier>(_client.Service, Url, ct);

        /// <summary>Fetches the product, or <c>null</c> when it does not exist.</summary>
        public Task<ProductIdentifier?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<ProductIdentifier>(_client.Service, Url, ct);

        /// <summary>Deletes the product.</summary>
        public Task DeleteAsync(CancellationToken ct = default)
            => FacadePlumbing.DeleteAsync(_client.Service, Url, ct);

        /// <summary>Fetches the current draft (Enterprise workflow feature).</summary>
        public Task<ProductIdentifier> GetDraftAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ProductIdentifier>(_client.Service, Url + "/draft", ct);

        /// <summary>Submits the draft for approval (Enterprise workflow feature).</summary>
        public Task SubmitProposalAsync(CancellationToken ct = default)
            => _client.Service.HttpPostAsync(Url + "/proposal", null, (Dictionary<string, string>?)null, ct);

        /// <summary>
        /// Fetches the parent product model when this product is a variant; <c>null</c> for
        /// simple products.
        /// </summary>
        public async Task<ProductModel?> GetParentModelAsync(CancellationToken ct = default)
        {
            var product = await GetAsync(ct).ConfigureAwait(false);
            if (string.IsNullOrEmpty(product.Parent))
                return null;
            return await _client.Products.Models[product.Parent].GetAsync(ct).ConfigureAwait(false);
        }
    }
}
