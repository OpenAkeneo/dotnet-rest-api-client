using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    public partial class AkeneoContext
    {

        #region Products

        /// <summary>
        /// Builds the query parameters used by the product streamers. Streamers use
        /// <c>pagination_type=search_after</c> because Akeneo caps page-based pagination at
        /// 10 000 items; keyset pagination has no such limit.
        /// </summary>
        private static Dictionary<string, string> BuildProductStreamParameters(string? search, string? scope, string? locales, bool withAssetShareLinks)
        {
            var queryParameters = new Dictionary<string, string>
            {
                ["pagination_type"] = "search_after",
                ["limit"] = "100"
            };

            if (!string.IsNullOrEmpty(search))
                queryParameters.Add("search", search);

            if (!string.IsNullOrEmpty(scope))
                queryParameters.Add("scope", scope);

            if (!string.IsNullOrEmpty(locales))
                queryParameters.Add("locales", locales);

            if (withAssetShareLinks)
                queryParameters.Add("with_asset_share_links", "true");

            return queryParameters;
        }

        /// <summary>Same shape as <see cref="BuildProductStreamParameters"/> for page-number listings.</summary>
        private static Dictionary<string, string> BuildProductPageParameters(int page, int limit, string? search, string? scope, string? locales, bool withAssetShareLinks)
        {
            var queryParameters = new Dictionary<string, string>
            {
                ["page"] = page.ToString(),
                ["limit"] = limit.ToString()
            };

            if (!string.IsNullOrEmpty(search))
                queryParameters.Add("search", search);

            if (!string.IsNullOrEmpty(scope))
                queryParameters.Add("scope", scope);

            if (!string.IsNullOrEmpty(locales))
                queryParameters.Add("locales", locales);

            if (withAssetShareLinks)
                queryParameters.Add("with_asset_share_links", "true");

            return queryParameters;
        }

        #region Product UUID

        /// <summary>Streams all UUID-based products, following keyset (<c>search_after</c>) pagination automatically — not subject to Akeneo's 10 000-item page-pagination limit.</summary>
        /// <param name="search">Optional JSON-encoded Akeneo search filter.</param>
        /// <param name="scope">Optional channel scope for attribute completeness filtering.</param>
        /// <param name="locales">Optional comma-separated locale codes.</param>
        /// <param name="withAssetShareLinks">When <c>true</c>, populates <c>linked_data</c> on asset_collection values with public CDN share link URLs.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<ProductUuid> StreamProductUuidsAsync(string? search = null, string? scope = null, string? locales = null, bool withAssetShareLinks = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<ProductUuid>(_service, "/api/rest/v1/products-uuid",
                BuildProductStreamParameters(search, scope, locales, withAssetShareLinks), PaginationStrategy.SearchAfter, ct);

        /// <summary>Returns all UUID-based products as a materialised list.</summary>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="scope">Optional channel scope.</param>
        /// <param name="locales">Optional comma-separated locale codes.</param>
        /// <param name="withAssetShareLinks">When <c>true</c>, populates <c>linked_data</c> on asset_collection values with public CDN share link URLs.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="ProductUuid"/> objects in the catalog.</returns>
        public Task<List<ProductUuid>> GetProductUuidListFullAsync(string? search = null, string? scope = null, string? locales = null, bool withAssetShareLinks = false, CancellationToken ct = default)
            => StreamProductUuidsAsync(search, scope, locales, withAssetShareLinks, ct).ToListAsync(ct);

        /// <summary>Returns a single page of UUID-based products.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="scope">Optional channel scope.</param>
        /// <param name="locales">Optional comma-separated locale codes.</param>
        /// <param name="withAssetShareLinks">When <c>true</c>, populates <c>linked_data</c> on asset_collection values with public CDN share link URLs.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="ProductUuidList"/> with HAL navigation links.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="page"/> or <paramref name="limit"/> is out of range.</exception>
        public Task<ProductUuidList> GetProductUuidListAsync(int page = 1, int limit = 100, string? search = null, string? scope = null, string? locales = null, bool withAssetShareLinks = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetProductUuidListAsync(BuildProductPageParameters(page, limit, search, scope, locales, withAssetShareLinks), ct);
        }

        /// <summary>Returns a UUID-based product page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="ProductUuidList"/> with HAL navigation links.</returns>
        public async Task<ProductUuidList> GetProductUuidListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/products-uuid";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<ProductUuid>(responseString, url);

            return new ProductUuidList { Links = links, Products = items };
        }

        /// <summary>Returns a single product by its UUID.</summary>
        /// <param name="uuid">Product UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="ProductUuid"/>.</returns>
        public Task<ProductUuid> GetProductUuidAsync(string uuid, CancellationToken ct = default)
            // Plumbing-level delegation: the facade handle takes a Guid, while this legacy
            // signature passes the caller's string through to the URL verbatim.
            => FacadePlumbing.GetAsync<ProductUuid>(_service, $"/api/rest/v1/products-uuid/{Uri.EscapeDataString(uuid)}", ct);

        /// <summary>Returns the current draft of a product by its UUID (requires the Workflow feature).</summary>
        /// <param name="uuid">Product UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The draft <see cref="ProductUuid"/>.</returns>
        public Task<ProductUuid> GetProductUuidDraftAsync(string uuid, CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ProductUuid>(_service, $"/api/rest/v1/products-uuid/{Uri.EscapeDataString(uuid)}/draft", ct);

        /// <summary>Creates or updates a product via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="product">The product to create or update. <see cref="ProductUuid.Uuid"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="ProductUuid"/> as returned by the API.</returns>
        public Task<ProductUuid> CreateOrUpdateProductUuidAsync(ProductUuid product, CancellationToken ct = default)
            => Client.Products.UpsertAsync(product, ct);

        /// <summary>
        /// Creates a new UUID-based product via HTTP POST and returns the created entity.
        /// <see cref="ProductUuid.Uuid"/> may be left <c>null</c> — Akeneo then generates the UUID,
        /// which is resolved from the 201 <c>Location</c> response header.
        /// </summary>
        /// <param name="product">The product to create.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created <see cref="ProductUuid"/>.</returns>
        public Task<ProductUuid> CreateProductUuidAsync(ProductUuid product, CancellationToken ct = default)
            => Client.Products.CreateAsync(product, ct);

        /// <summary>Deletes a UUID-based product.</summary>
        /// <param name="uuid">The product UUID to delete.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task DeleteProductUuidAsync(string uuid, CancellationToken ct = default)
            => FacadePlumbing.DeleteAsync(_service, $"/api/rest/v1/products-uuid/{Uri.EscapeDataString(uuid)}", ct);

        /// <summary>Submits a draft of a UUID-based product for approval (requires the Workflow feature).</summary>
        /// <param name="uuid">The product UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task SubmitProductUuidProposalAsync(string uuid, CancellationToken ct = default)
            => _service.HttpPostAsync($"/api/rest/v1/products-uuid/{Uri.EscapeDataString(uuid)}/proposal", null, (Dictionary<string, string>?)null, ct);

        /// <summary>Searches UUID-based products using a POST body (supports large search payloads).</summary>
        /// <param name="searchBody">JSON search payload as defined by the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="ProductUuidList"/> with HAL navigation links.</returns>
        public async Task<ProductUuidList> SearchProductUuidsAsync(string searchBody, CancellationToken ct = default)
        {
            var url = "/api/rest/v1/products-uuid/search";
            var responseString = await _service.HttpPostAsync(url, searchBody, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<ProductUuid>(responseString, url);
            return new ProductUuidList { Links = links, Products = items };
        }

        #endregion

        #region Product identifier

        /// <summary>Streams all identifier-based products (legacy API), following keyset (<c>search_after</c>) pagination automatically — not subject to Akeneo's 10 000-item page-pagination limit.</summary>
        /// <param name="search">Optional JSON-encoded Akeneo search filter.</param>
        /// <param name="scope">Optional channel scope.</param>
        /// <param name="locales">Optional comma-separated locale codes.</param>
        /// <param name="withAssetShareLinks">When <c>true</c>, populates <c>linked_data</c> on asset_collection values with public CDN share link URLs.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<ProductIdentifier> StreamProductIdentifiersAsync(string? search = null, string? scope = null, string? locales = null, bool withAssetShareLinks = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<ProductIdentifier>(_service, "/api/rest/v1/products",
                BuildProductStreamParameters(search, scope, locales, withAssetShareLinks), PaginationStrategy.SearchAfter, ct);

        /// <summary>Returns all identifier-based products as a materialised list.</summary>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="scope">Optional channel scope.</param>
        /// <param name="locales">Optional comma-separated locale codes.</param>
        /// <param name="withAssetShareLinks">When <c>true</c>, populates <c>linked_data</c> on asset_collection values with public CDN share link URLs.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="ProductIdentifier"/> objects in the catalog.</returns>
        public Task<List<ProductIdentifier>> GetProductIdentifierListFullAsync(string? search = null, string? scope = null, string? locales = null, bool withAssetShareLinks = false, CancellationToken ct = default)
            => StreamProductIdentifiersAsync(search, scope, locales, withAssetShareLinks, ct).ToListAsync(ct);

        /// <summary>Returns a single page of identifier-based products.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="scope">Optional channel scope.</param>
        /// <param name="locales">Optional comma-separated locale codes.</param>
        /// <param name="withAssetShareLinks">When <c>true</c>, populates <c>linked_data</c> on asset_collection values with public CDN share link URLs.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="ProductIdentifierList"/> with HAL navigation links.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="page"/> or <paramref name="limit"/> is out of range.</exception>
        public Task<ProductIdentifierList> GetProductIdentifierListAsync(int page = 1, int limit = 100, string? search = null, string? scope = null, string? locales = null, bool withAssetShareLinks = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetProductIdentifierListAsync(BuildProductPageParameters(page, limit, search, scope, locales, withAssetShareLinks), ct);
        }

        /// <summary>Returns an identifier-based product page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="ProductIdentifierList"/> with HAL navigation links.</returns>
        public async Task<ProductIdentifierList> GetProductIdentifierListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/products";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<ProductIdentifier>(responseString, url);

            return new ProductIdentifierList { Links = links, Products = items };
        }

        /// <summary>Returns a single product by its identifier (SKU).</summary>
        /// <param name="identifier">The product identifier (SKU).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="ProductIdentifier"/>.</returns>
        public Task<ProductIdentifier> GetProductIdentifierAsync(string identifier, CancellationToken ct = default)
            => Client.Products.BySku(identifier).GetAsync(ct);

        /// <summary>Returns the current draft of a product by its identifier (requires the Workflow feature).</summary>
        /// <param name="identifier">The product identifier (SKU).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The draft <see cref="ProductIdentifier"/>.</returns>
        public Task<ProductIdentifier> GetProductIdentifierDraftAsync(string identifier, CancellationToken ct = default)
            => Client.Products.BySku(identifier).GetDraftAsync(ct);

        /// <summary>Creates or updates an identifier-based product via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="product">The product to create or update. <see cref="ProductIdentifier.Identifier"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="ProductIdentifier"/> as returned by the API.</returns>
        public Task<ProductIdentifier> CreateOrUpdateProductIdentifierAsync(ProductIdentifier product, CancellationToken ct = default)
            => Client.Products.UpsertAsync(product, ct);

        /// <summary>Creates a new identifier-based product via HTTP POST and returns the created entity.</summary>
        /// <param name="product">The product to create.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created <see cref="ProductIdentifier"/>.</returns>
        public Task<ProductIdentifier> CreateProductIdentifierAsync(ProductIdentifier product, CancellationToken ct = default)
            => Client.Products.CreateAsync(product, ct);

        /// <summary>Deletes an identifier-based product.</summary>
        /// <param name="identifier">The product identifier (SKU) to delete.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task DeleteProductIdentifierAsync(string identifier, CancellationToken ct = default)
            => Client.Products.BySku(identifier).DeleteAsync(ct);

        /// <summary>Submits a draft of an identifier-based product for approval (requires the Workflow feature).</summary>
        /// <param name="identifier">The product identifier (SKU).</param>
        /// <param name="ct">Cancellation token.</param>
        public Task SubmitProductIdentifierProposalAsync(string identifier, CancellationToken ct = default)
            => Client.Products.BySku(identifier).SubmitProposalAsync(ct);

        #endregion

        #region Product model

        /// <summary>Streams all product models, following keyset (<c>search_after</c>) pagination automatically — not subject to Akeneo's 10 000-item page-pagination limit.</summary>
        /// <param name="search">Optional JSON-encoded Akeneo search filter.</param>
        /// <param name="scope">Optional channel scope.</param>
        /// <param name="locales">Optional comma-separated locale codes.</param>
        /// <param name="withAssetShareLinks">When <c>true</c>, populates <c>linked_data</c> on asset_collection values with public CDN share link URLs.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<ProductModel> StreamProductModelsAsync(string? search = null, string? scope = null, string? locales = null, bool withAssetShareLinks = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<ProductModel>(_service, "/api/rest/v1/product-models",
                BuildProductStreamParameters(search, scope, locales, withAssetShareLinks), PaginationStrategy.SearchAfter, ct);

        /// <summary>Returns all product models as a materialised list.</summary>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="scope">Optional channel scope.</param>
        /// <param name="locales">Optional comma-separated locale codes.</param>
        /// <param name="withAssetShareLinks">When <c>true</c>, populates <c>linked_data</c> on asset_collection values with public CDN share link URLs.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="ProductModel"/> objects in the catalog.</returns>
        public Task<List<ProductModel>> GetProductModelListFullAsync(string? search = null, string? scope = null, string? locales = null, bool withAssetShareLinks = false, CancellationToken ct = default)
            => StreamProductModelsAsync(search, scope, locales, withAssetShareLinks, ct).ToListAsync(ct);

        /// <summary>Returns a single page of product models.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="scope">Optional channel scope.</param>
        /// <param name="locales">Optional comma-separated locale codes.</param>
        /// <param name="withAssetShareLinks">When <c>true</c>, populates <c>linked_data</c> on asset_collection values with public CDN share link URLs.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="ProductModelList"/> with HAL navigation links.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="page"/> or <paramref name="limit"/> is out of range.</exception>
        public Task<ProductModelList> GetProductModelListAsync(int page = 1, int limit = 100, string? search = null, string? scope = null, string? locales = null, bool withAssetShareLinks = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetProductModelListAsync(BuildProductPageParameters(page, limit, search, scope, locales, withAssetShareLinks), ct);
        }

        /// <summary>Returns a product model page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="ProductModelList"/> with HAL navigation links.</returns>
        public async Task<ProductModelList> GetProductModelListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/product-models";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<ProductModel>(responseString, url);

            return new ProductModelList { Links = links, ProductModels = items };
        }

        /// <summary>Returns a single product model by its code.</summary>
        /// <param name="code">The product model code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="ProductModel"/>.</returns>
        public Task<ProductModel> GetProductModelAsync(string code, CancellationToken ct = default)
            => Client.Products.Models[code].GetAsync(ct);

        /// <summary>Returns the current draft of a product model by its code (requires the Workflow feature).</summary>
        /// <param name="code">The product model code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The draft <see cref="ProductModel"/>.</returns>
        public Task<ProductModel> GetProductModelDraftAsync(string code, CancellationToken ct = default)
            => Client.Products.Models[code].GetDraftAsync(ct);

        /// <summary>Creates or updates a product model via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="productModel">The product model to create or update. <see cref="ProductModel.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="ProductModel"/> as returned by the API.</returns>
        public Task<ProductModel> CreateOrUpdateProductModelAsync(ProductModel productModel, CancellationToken ct = default)
            => Client.Products.Models.UpsertAsync(productModel, ct);

        /// <summary>Creates a new product model via HTTP POST and returns the created entity.</summary>
        /// <param name="productModel">The product model to create.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created <see cref="ProductModel"/>.</returns>
        public Task<ProductModel> CreateProductModelAsync(ProductModel productModel, CancellationToken ct = default)
            => Client.Products.Models.CreateAsync(productModel, ct);

        /// <summary>Deletes a product model by its code.</summary>
        /// <param name="code">The product model code to delete.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task DeleteProductModelAsync(string code, CancellationToken ct = default)
            => Client.Products.Models[code].DeleteAsync(ct);

        /// <summary>Submits a draft of a product model for approval (requires the Workflow feature).</summary>
        /// <param name="code">The product model code.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task SubmitProductModelProposalAsync(string code, CancellationToken ct = default)
            => Client.Products.Models[code].SubmitProposalAsync(ct);

        #endregion

        #region Product media file

        /// <summary>Streams all product media files, following HAL pagination automatically.</summary>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<ProductMediaFile> StreamProductMediaFilesAsync(CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<ProductMediaFile>(_service, "/api/rest/v1/media-files", PageQuery(false), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all product media files as a materialised list.</summary>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="ProductMediaFile"/> objects.</returns>
        public Task<List<ProductMediaFile>> GetProductMediaFileListFullAsync(CancellationToken ct = default)
            => StreamProductMediaFilesAsync(ct).ToListAsync(ct);

        /// <summary>Returns a single page of product media files.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="withCount">Include total count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="ProductMediaFileList"/> with HAL navigation links.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="page"/> or <paramref name="limit"/> is out of range.</exception>
        public Task<ProductMediaFileList> GetProductMediaFileListAsync(int page = 1, int limit = 100, bool withCount = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetProductMediaFileListAsync(PageQuery(withCount, page, limit), ct);
        }

        /// <summary>Returns a product media file page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="ProductMediaFileList"/> with HAL navigation links.</returns>
        public async Task<ProductMediaFileList> GetProductMediaFileListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/media-files";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<ProductMediaFile>(responseString, url);

            return new ProductMediaFileList { Links = links, MediaFiles = items };
        }

        /// <summary>Returns the metadata for a single product media file by its code.</summary>
        /// <param name="code">The media file code (may contain path segments separated by <c>/</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="ProductMediaFile"/>.</returns>
        public Task<ProductMediaFile> GetProductMediaFileAsync(string code, CancellationToken ct = default)
            => Client.Products.MediaFiles[code].GetAsync(ct);

        /// <summary>Downloads the binary content of a product media file.</summary>
        /// <param name="code">The media file code (may contain path segments separated by <c>/</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Raw file bytes.</returns>
        public Task<byte[]> DownloadProductMediaFileAsync(string code, CancellationToken ct = default)
            => Client.Products.MediaFiles[code].DownloadAsync(ct);

        /// <summary>Downloads a product media file as an unbuffered stream (for large files). Dispose the stream to release the HTTP response.</summary>
        /// <param name="code">The media file code (may contain path segments separated by <c>/</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A stream over the file content.</returns>
        public Task<Stream> DownloadProductMediaFileStreamAsync(string code, CancellationToken ct = default)
            => Client.Products.MediaFiles[code].OpenReadAsync(ct);

        /// <summary>
        /// Uploads a product media file and returns the created media-file code (resolved from the
        /// 201 response headers). Akeneo links the upload to the attribute value described by
        /// <paramref name="productJson"/> or <paramref name="productModelJson"/> — the API requires
        /// exactly one of the two.
        /// </summary>
        /// <param name="fileBytes">Raw file bytes.</param>
        /// <param name="fileName">Original file name (e.g. <c>photo.jpg</c>).</param>
        /// <param name="contentType">MIME type (e.g. <c>image/jpeg</c>).</param>
        /// <param name="productJson">
        /// JSON object with the target product reference, e.g.
        /// <c>{"identifier":"my-sku","attribute":"picture","scope":null,"locale":null}</c>.
        /// </param>
        /// <param name="productModelJson">
        /// JSON object with the target product model reference, e.g.
        /// <c>{"code":"my-model","attribute":"picture","scope":null,"locale":null}</c>.
        /// </param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created media-file code.</returns>
        /// <exception cref="ArgumentException">Thrown when both <paramref name="productJson"/> and <paramref name="productModelJson"/> are provided.</exception>
        public Task<string> UploadProductMediaFileAsync(byte[] fileBytes, string fileName, string contentType, string? productJson = null, string? productModelJson = null, CancellationToken ct = default)
        {
            // POST /media-files requires a "product" or "product_model" part alongside "file"
            // (exactly one of the two, per the Akeneo REST API spec).
            if (productJson != null && productModelJson != null)
                throw new ArgumentException("Provide either productJson or productModelJson, not both.", nameof(productModelJson));

            Dictionary<string, string>? extraParts = null;
            if (productJson != null)
                extraParts = new() { ["product"] = productJson };
            else if (productModelJson != null)
                extraParts = new() { ["product_model"] = productModelJson };

            return _service.HttpPostMultipartAsync("/api/rest/v1/media-files", "file", fileBytes, fileName, contentType, extraParts, ct);
        }

        #endregion

        #endregion

    }
}
