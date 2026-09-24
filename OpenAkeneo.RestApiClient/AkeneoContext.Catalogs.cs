using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    public partial class AkeneoContext
    {

        #region Catalogs

        /// <summary>Returns a page of catalogs (Catalog for Apps feature).</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A <see cref="CatalogList"/> with HAL navigation links.</returns>
        public async Task<CatalogList> GetCatalogListAsync(int page = 1, int limit = 100, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            var url = $"/api/rest/v1/catalogs?page={page}&limit={limit}";
            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<Catalog>(responseString, url);

            return new CatalogList { Links = links, Catalogs = items };
        }

        /// <summary>Streams all catalogs, following HAL pagination automatically.</summary>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<Catalog> StreamCatalogsAsync(CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<Catalog>(_service, "/api/rest/v1/catalogs", PageOnlyQuery(), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all catalogs as a materialised list.</summary>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="Catalog"/> objects.</returns>
        public Task<List<Catalog>> GetCatalogListFullAsync(CancellationToken ct = default)
            => StreamCatalogsAsync(ct).ToListAsync(ct);

        /// <summary>Returns a single catalog by its ID.</summary>
        /// <param name="id">The catalog UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="Catalog"/>.</returns>
        public Task<Catalog> GetCatalogAsync(string id, CancellationToken ct = default)
            => Client.Catalogs[id].GetAsync(ct);

        /// <summary>Returns a page of product UUIDs belonging to a catalog.</summary>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="searchAfter">Cursor for keyset pagination. This endpoint paginates only via <c>search_after</c>.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A <see cref="CatalogProductUuidList"/> with HAL navigation links.</returns>
        public async Task<CatalogProductUuidList> GetCatalogProductUuidListAsync(string catalogId, int limit = 100, string? searchAfter = null, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateLimit(limit);
            var url = $"/api/rest/v1/catalogs/{Uri.EscapeDataString(catalogId)}/product-uuids?limit={limit}";
            if (!string.IsNullOrEmpty(searchAfter))
                url += $"&search_after={Uri.EscapeDataString(searchAfter)}";
            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<string>(responseString, url);

            return new CatalogProductUuidList { Links = links, Uuids = items };
        }

        /// <summary>Returns a page of full product objects belonging to a catalog.</summary>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="searchAfter">Cursor for keyset pagination. This endpoint paginates only via <c>search_after</c>.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A <see cref="ProductUuidList"/> with HAL navigation links.</returns>
        public async Task<ProductUuidList> GetCatalogProductListAsync(string catalogId, int limit = 100, string? searchAfter = null, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateLimit(limit);
            var url = $"/api/rest/v1/catalogs/{Uri.EscapeDataString(catalogId)}/products?limit={limit}";
            if (!string.IsNullOrEmpty(searchAfter))
                url += $"&search_after={Uri.EscapeDataString(searchAfter)}";
            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<ProductUuid>(responseString, url);

            return new ProductUuidList { Links = links, Products = items };
        }

        /// <summary>Streams all product UUIDs belonging to a catalog, following HAL pagination automatically.</summary>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>An async stream of product UUID strings.</returns>
        public IAsyncEnumerable<string> StreamCatalogProductUuidsAsync(string catalogId, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<string>(_service,
                $"/api/rest/v1/catalogs/{Uri.EscapeDataString(catalogId)}/product-uuids",
                new Dictionary<string, string> { ["limit"] = "100" }, PaginationStrategy.SearchAfter, ct);

        /// <summary>Returns all product UUIDs belonging to a catalog as a materialised list.</summary>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all product UUID strings.</returns>
        public Task<List<string>> GetCatalogProductUuidListFullAsync(string catalogId, CancellationToken ct = default)
            => StreamCatalogProductUuidsAsync(catalogId, ct).ToListAsync(ct);

        /// <summary>Streams all full product objects belonging to a catalog, following HAL pagination automatically.</summary>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>An async stream of <see cref="ProductUuid"/> objects.</returns>
        public IAsyncEnumerable<ProductUuid> StreamCatalogProductsAsync(string catalogId, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<ProductUuid>(_service,
                $"/api/rest/v1/catalogs/{Uri.EscapeDataString(catalogId)}/products",
                new Dictionary<string, string> { ["limit"] = "100" }, PaginationStrategy.SearchAfter, ct);

        /// <summary>Returns all full product objects belonging to a catalog as a materialised list.</summary>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="ProductUuid"/> objects.</returns>
        public Task<List<ProductUuid>> GetCatalogProductListFullAsync(string catalogId, CancellationToken ct = default)
            => StreamCatalogProductsAsync(catalogId, ct).ToListAsync(ct);

        /// <summary>Returns a single catalog product by its UUID.</summary>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="uuid">The product UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="ProductUuid"/>.</returns>
        public Task<ProductUuid> GetCatalogProductAsync(string catalogId, string uuid, CancellationToken ct = default)
            => Client.Catalogs[catalogId].Products.GetAsync(uuid, ct);

        /// <summary>Returns a raw JSON string of mapped products for a catalog. The schema depends on the catalog's mapping configuration.</summary>
        /// <remarks>This endpoint paginates only via <c>search_after</c>; extract the cursor from the response's <c>next</c> link.</remarks>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="searchAfter">Cursor for keyset pagination.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Raw JSON response string.</returns>
        public Task<string> GetCatalogMappedProductListAsync(string catalogId, int limit = 100, string? searchAfter = null, CancellationToken ct = default)
            => Client.Catalogs[catalogId].Mapped.GetProductsRawAsync(limit, searchAfter, ct);

        /// <summary>Returns a raw JSON string of mapped product models for a catalog.</summary>
        /// <remarks>This endpoint paginates only via <c>search_after</c>; extract the cursor from the response's <c>next</c> link.</remarks>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="searchAfter">Cursor for keyset pagination.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Raw JSON response string.</returns>
        public Task<string> GetCatalogMappedModelListAsync(string catalogId, int limit = 100, string? searchAfter = null, CancellationToken ct = default)
            => Client.Catalogs[catalogId].Mapped.GetModelsRawAsync(limit, searchAfter, ct);

        /// <summary>Returns a raw JSON string of mapped variants of a product model for a catalog.</summary>
        /// <remarks>This endpoint paginates only via <c>search_after</c>; extract the cursor from the response's <c>next</c> link.</remarks>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="modelCode">The product model code whose variants to retrieve.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="searchAfter">Cursor for keyset pagination.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Raw JSON response string.</returns>
        public Task<string> GetCatalogMappedVariantListAsync(string catalogId, string modelCode, int limit = 100, string? searchAfter = null, CancellationToken ct = default)
            => Client.Catalogs[catalogId].Mapped.GetModelVariantsRawAsync(modelCode, limit, searchAfter, ct);

        /// <summary>Returns the product mapping schema defined for a catalog.</summary>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The <see cref="CatalogMappingSchema"/> for the catalog.</returns>
        public Task<CatalogMappingSchema> GetCatalogMappingSchemaAsync(string catalogId, CancellationToken ct = default)
            => Client.Catalogs[catalogId].MappingSchema.GetAsync(ct);

        /// <summary>Creates a new catalog and returns the created entity.</summary>
        /// <param name="catalog">The catalog to create (must include at least <c>name</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created <see cref="Catalog"/>.</returns>
        public Task<Catalog> CreateCatalogAsync(Catalog catalog, CancellationToken ct = default)
            => Client.Catalogs.CreateAsync(catalog, ct);

        /// <summary>Updates a catalog's properties (e.g. name, enabled) and returns the updated entity.</summary>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="catalog">The properties to update.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="Catalog"/>.</returns>
        public Task<Catalog> UpdateCatalogAsync(string catalogId, Catalog catalog, CancellationToken ct = default)
            => Client.Catalogs[catalogId].UpsertAsync(catalog, ct);

        /// <summary>Deletes a catalog.</summary>
        /// <param name="catalogId">The catalog UUID to delete.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task DeleteCatalogAsync(string catalogId, CancellationToken ct = default)
            => Client.Catalogs[catalogId].DeleteAsync(ct);

        /// <summary>Duplicates an existing catalog and returns the new catalog.</summary>
        /// <param name="catalogId">The UUID of the catalog to duplicate.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The newly created duplicate <see cref="Catalog"/>.</returns>
        public Task<Catalog> DuplicateCatalogAsync(string catalogId, CancellationToken ct = default)
            => Client.Catalogs[catalogId].DuplicateAsync(ct);

        /// <summary>Creates or replaces the product mapping schema for a catalog.</summary>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="schemaJson">The mapping schema as a raw JSON string.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Response body string (typically empty on success).</returns>
        public Task<string> SetCatalogMappingSchemaAsync(string catalogId, string schemaJson, CancellationToken ct = default)
            => _service.HttpPutAsync($"/api/rest/v1/catalogs/{Uri.EscapeDataString(catalogId)}/mapping-schemas/product", schemaJson, ct);

        /// <summary>Deletes the product mapping schema for a catalog.</summary>
        /// <param name="catalogId">The catalog UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task DeleteCatalogMappingSchemaAsync(string catalogId, CancellationToken ct = default)
            => Client.Catalogs[catalogId].MappingSchema.DeleteAsync(ct);

        #endregion


    }
}
