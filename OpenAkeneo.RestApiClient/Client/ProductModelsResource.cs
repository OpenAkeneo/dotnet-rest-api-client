using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// Product models — the interior nodes of the variant tree (they hold values shared by
    /// their variant products). A distinct type from products (different schema); reached via
    /// <c>client.Products.Models</c>.
    /// </summary>
    public sealed class ProductModelsResource
    {
        private const string Path = "/api/rest/v1/product-models";

        private readonly AkeneoClient _client;

        internal ProductModelsResource(AkeneoClient client) => _client = client;

        /// <summary>A handle on one product model by its code.</summary>
        public ProductModelHandle this[string code]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(code);
                return new ProductModelHandle(_client, code);
            }
        }

        /// <summary>
        /// Returns one page of product models; continue with <see cref="Page{T}.GetNextAsync"/>.
        /// Walking the whole listing this way is safe at any size: at Akeneo's 10 000-item
        /// page-pagination ceiling the continuation switches to <c>search_after</c> on its own.
        /// </summary>
        /// <param name="query">Query options; <c>null</c> for defaults. (Product-only options such as <c>WithCompletenesses</c> are ignored by this endpoint.)</param>
        /// <param name="ct">Cancellation token.</param>
        public Task<Page<ProductModel>> ListAsync(ProductQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ProductQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<ProductModel>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all matching product models lazily via <c>search_after</c> keyset pagination (no 10k page ceiling).</summary>
        /// <param name="query">Query options; <c>null</c> for defaults.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<ProductModel> StreamAsync(ProductQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ProductQuery()).ToParameters();
            parameters["pagination_type"] = "search_after";
            return FacadePlumbing.StreamAsync<ProductModel>(_client.Service, Path, parameters, PaginationStrategy.SearchAfter, ct);
        }

        /// <summary>Creates or updates one product model (PATCH-merge), then returns the refreshed entity.</summary>
        /// <param name="productModel">The model; <see cref="ProductModel.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task<ProductModel> UpsertAsync(ProductModel productModel, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(productModel);
            ArgumentException.ThrowIfNullOrEmpty(productModel.Code);
            var url = $"{Path}/{Uri.EscapeDataString(productModel.Code)}";
            var body = JsonSerializer.Serialize(productModel);
            return FacadePlumbing.UpsertAsync(_client.Service, url, body,
                ct2 => FacadePlumbing.GetAsync<ProductModel>(_client.Service, url, ct2), ct);
        }

        /// <summary>Creates or updates many product models in one HTTP call per 100 items.</summary>
        /// <param name="productModels">The models to upsert.</param>
        /// <param name="ct">Cancellation token.</param>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<ProductModel> productModels, CancellationToken ct = default)
            => new(await BulkOperations.UpsertNdjsonAsync(_client.Service, Path, productModels, ct).ConfigureAwait(false));

        /// <summary>Creates a new product model via POST (fails with 422 if it already exists).</summary>
        /// <param name="productModel">The model to create; <see cref="ProductModel.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        public async Task<ProductModel> CreateAsync(ProductModel productModel, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(productModel);
            ArgumentException.ThrowIfNullOrEmpty(productModel.Code);
            var body = JsonSerializer.Serialize(productModel);
            await _client.Service.HttpPostAsync(Path, body, ct).ConfigureAwait(false);
            return await FacadePlumbing.GetAsync<ProductModel>(_client.Service, $"{Path}/{Uri.EscapeDataString(productModel.Code)}", ct).ConfigureAwait(false);
        }
    }

    /// <summary>A product model by code, with variant-tree navigation.</summary>
    public readonly struct ProductModelHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _code;

        internal ProductModelHandle(AkeneoClient client, string code)
        {
            _client = client;
            _code = code;
        }

        private string Url => $"/api/rest/v1/product-models/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the product model; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<ProductModel> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ProductModel>(_client.Service, Url, ct);

        /// <summary>Fetches the product model, or <c>null</c> when it does not exist.</summary>
        public Task<ProductModel?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<ProductModel>(_client.Service, Url, ct);

        /// <summary>Deletes the product model.</summary>
        public Task DeleteAsync(CancellationToken ct = default)
            => FacadePlumbing.DeleteAsync(_client.Service, Url, ct);

        /// <summary>Fetches the current draft (Enterprise workflow feature).</summary>
        public Task<ProductModel> GetDraftAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ProductModel>(_client.Service, Url + "/draft", ct);

        /// <summary>Submits the draft for approval (Enterprise workflow feature).</summary>
        public Task SubmitProposalAsync(CancellationToken ct = default)
            => _client.Service.HttpPostAsync(Url + "/proposal", null, (Dictionary<string, string>?)null, ct);

        /// <summary>
        /// The variant products under this model (server-side <c>parent</c> filter). Live-observed:
        /// for a root model with sub-models the API matches across the whole tree, so this yields
        /// the leaf products even when their direct parent is a sub-model.
        /// </summary>
        public VariantsAccessor Variants => new(_client, _code);

        /// <summary>The child models whose <c>parent</c> is this model (two-level variation trees).</summary>
        public SubModelsAccessor SubModels => new(_client, _code);
    }

    /// <summary>
    /// Streams/lists the variant products of one product model. The API's <c>parent</c> filter
    /// matches the full model tree, so a root model yields all its leaf products.
    /// </summary>
    public readonly struct VariantsAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _modelCode;

        internal VariantsAccessor(AkeneoClient client, string modelCode)
        {
            _client = client;
            _modelCode = modelCode;
        }

        /// <summary>Streams all variant products of the model.</summary>
        public IAsyncEnumerable<ProductUuid> StreamAsync(CancellationToken ct = default)
            => _client.Products.StreamAsync(new ProductQuery { Search = ParentFilter(_modelCode) }, ct);

        /// <summary>Returns one page of variant products.</summary>
        public Task<Page<ProductUuid>> ListAsync(int pageSize = 100, CancellationToken ct = default)
            => _client.Products.ListAsync(new ProductQuery { Search = ParentFilter(_modelCode), PageSize = pageSize }, ct);

        internal static string ParentFilter(string code)
            => JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["parent"] = new[] { new Dictionary<string, string> { ["operator"] = "=", ["value"] = code } }
            });
    }

    /// <summary>Streams/lists the child models of one product model (two-level variation).</summary>
    public readonly struct SubModelsAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _modelCode;

        internal SubModelsAccessor(AkeneoClient client, string modelCode)
        {
            _client = client;
            _modelCode = modelCode;
        }

        /// <summary>Streams all child models of the model.</summary>
        public IAsyncEnumerable<ProductModel> StreamAsync(CancellationToken ct = default)
            => _client.Products.Models.StreamAsync(new ProductQuery { Search = VariantsAccessor.ParentFilter(_modelCode) }, ct);

        /// <summary>Returns one page of child models.</summary>
        public Task<Page<ProductModel>> ListAsync(int pageSize = 100, CancellationToken ct = default)
            => _client.Products.Models.ListAsync(new ProductQuery { Search = VariantsAccessor.ParentFilter(_modelCode), PageSize = pageSize }, ct);
    }
}
