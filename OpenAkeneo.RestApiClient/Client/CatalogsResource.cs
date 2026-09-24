using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>Catalogs for Apps (feature-gated: classic connection tokens get 403/404 here).</summary>
    public sealed class CatalogsResource
    {
        private const string Path = "/api/rest/v1/catalogs";

        private readonly AkeneoClient _client;

        internal CatalogsResource(AkeneoClient client) => _client = client;

        /// <summary>A handle on one catalog by its UUID.</summary>
        public CatalogHandle this[string id]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(id);
                return new CatalogHandle(_client, id);
            }
        }

        /// <summary>Returns one page of catalogs; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<Catalog>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<Catalog>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all catalogs lazily across all pages.</summary>
        public IAsyncEnumerable<Catalog> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<Catalog>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Creates a new catalog and returns the created entity (this POST returns a body).</summary>
        public async Task<Catalog> CreateAsync(Catalog catalog, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(catalog);
            var response = await _client.Service.HttpPostAsync(Path, JsonSerializer.Serialize(catalog), ct).ConfigureAwait(false);
            return AkeneoContextHelpers.DeserializeOrThrow<Catalog>(response, Path);
        }
    }

    /// <summary>One catalog by UUID, with its product listings and mapping schema.</summary>
    public readonly struct CatalogHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _id;

        internal CatalogHandle(AkeneoClient client, string id)
        {
            _client = client;
            _id = id;
        }

        private string Url => $"/api/rest/v1/catalogs/{Uri.EscapeDataString(_id)}";

        /// <summary>Fetches the catalog; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<Catalog> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<Catalog>(_client.Service, Url, ct);

        /// <summary>Fetches the catalog, or <c>null</c> when it does not exist.</summary>
        public Task<Catalog?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<Catalog>(_client.Service, Url, ct);

        /// <summary>Updates the catalog's properties (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<Catalog> UpsertAsync(Catalog catalog, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(catalog);
            var url = Url;
            var service = _client.Service;
            return FacadePlumbing.UpsertAsync(service, url, JsonSerializer.Serialize(catalog),
                ct2 => FacadePlumbing.GetAsync<Catalog>(service, url, ct2), ct);
        }

        /// <summary>Deletes the catalog.</summary>
        public Task DeleteAsync(CancellationToken ct = default)
            => FacadePlumbing.DeleteAsync(_client.Service, Url, ct);

        /// <summary>Duplicates the catalog and returns the new one.</summary>
        public async Task<Catalog> DuplicateAsync(CancellationToken ct = default)
        {
            var url = Url + "/duplicate";
            var response = await _client.Service.HttpPostAsync(url, string.Empty, ct).ConfigureAwait(false);
            return AkeneoContextHelpers.DeserializeOrThrow<Catalog>(response, url);
        }

        /// <summary>The full product objects belonging to this catalog.</summary>
        public CatalogProductsAccessor Products => new(_client, _id);

        /// <summary>The mapped-product/model projections (raw JSON — their shape depends on the mapping schema).</summary>
        public CatalogMappedAccessor Mapped => new(_client, _id);

        /// <summary>The product mapping schema of this catalog.</summary>
        public CatalogMappingSchemaAccessor MappingSchema => new(_client, _id);
    }

    /// <summary>Products (and product UUIDs) of one catalog. Keyset pagination only.</summary>
    public readonly struct CatalogProductsAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _catalogId;

        internal CatalogProductsAccessor(AkeneoClient client, string catalogId)
        {
            _client = client;
            _catalogId = catalogId;
        }

        private string Base => $"/api/rest/v1/catalogs/{Uri.EscapeDataString(_catalogId)}";

        private static Dictionary<string, string> Parameters(int pageSize)
        {
            AkeneoContextHelpers.ValidateLimit(pageSize);
            return new Dictionary<string, string> { ["limit"] = pageSize.ToString() };
        }

        /// <summary>Fetches one catalog product by UUID.</summary>
        public Task<ProductUuid> GetAsync(string uuid, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(uuid);
            return FacadePlumbing.GetAsync<ProductUuid>(_client.Service, $"{Base}/products/{Uri.EscapeDataString(uuid)}", ct);
        }

        /// <summary>Returns one page of full product objects; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<ProductUuid>> ListAsync(int pageSize = 100, CancellationToken ct = default)
            => FacadePlumbing.GetPageAsync<ProductUuid>(_client.Service, Base + "/products", Parameters(pageSize), PaginationStrategy.SearchAfter, ct);

        /// <summary>Streams all full product objects lazily.</summary>
        public IAsyncEnumerable<ProductUuid> StreamAsync(int pageSize = 100, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<ProductUuid>(_client.Service, Base + "/products", Parameters(pageSize), PaginationStrategy.SearchAfter, ct);

        /// <summary>Returns one page of product UUID strings.</summary>
        public Task<Page<string>> ListUuidsAsync(int pageSize = 100, CancellationToken ct = default)
            => FacadePlumbing.GetPageAsync<string>(_client.Service, Base + "/product-uuids", Parameters(pageSize), PaginationStrategy.SearchAfter, ct);

        /// <summary>Streams all product UUID strings lazily.</summary>
        public IAsyncEnumerable<string> StreamUuidsAsync(int pageSize = 100, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<string>(_client.Service, Base + "/product-uuids", Parameters(pageSize), PaginationStrategy.SearchAfter, ct);
    }

    /// <summary>Mapped products/models of one catalog (raw JSON responses by design).</summary>
    public readonly struct CatalogMappedAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _catalogId;

        internal CatalogMappedAccessor(AkeneoClient client, string catalogId)
        {
            _client = client;
            _catalogId = catalogId;
        }

        private string Base => $"/api/rest/v1/catalogs/{Uri.EscapeDataString(_catalogId)}";

        private Task<string> GetRawAsync(string suffix, int pageSize, string? searchAfter, CancellationToken ct)
        {
            AkeneoContextHelpers.ValidateLimit(pageSize);
            var url = $"{Base}/{suffix}?limit={pageSize}";
            if (!string.IsNullOrEmpty(searchAfter))
                url += $"&search_after={Uri.EscapeDataString(searchAfter)}";
            return _client.Service.HttpGetAsync(url, ct);
        }

        /// <summary>Returns a raw JSON page of mapped products (shape depends on the mapping schema).</summary>
        public Task<string> GetProductsRawAsync(int pageSize = 100, string? searchAfter = null, CancellationToken ct = default)
            => GetRawAsync("mapped-products", pageSize, searchAfter, ct);

        /// <summary>Returns a raw JSON page of mapped product models.</summary>
        public Task<string> GetModelsRawAsync(int pageSize = 100, string? searchAfter = null, CancellationToken ct = default)
            => GetRawAsync("mapped-models", pageSize, searchAfter, ct);

        /// <summary>Returns a raw JSON page of the mapped variants of one model.</summary>
        public Task<string> GetModelVariantsRawAsync(string modelCode, int pageSize = 100, string? searchAfter = null, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(modelCode);
            return GetRawAsync($"mapped-models/{Uri.EscapeDataString(modelCode)}/variants", pageSize, searchAfter, ct);
        }
    }

    /// <summary>The product mapping schema of one catalog.</summary>
    public readonly struct CatalogMappingSchemaAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _catalogId;

        internal CatalogMappingSchemaAccessor(AkeneoClient client, string catalogId)
        {
            _client = client;
            _catalogId = catalogId;
        }

        private string Url => $"/api/rest/v1/catalogs/{Uri.EscapeDataString(_catalogId)}/mapping-schemas/product";

        /// <summary>Fetches the mapping schema.</summary>
        public Task<CatalogMappingSchema> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<CatalogMappingSchema>(_client.Service, Url, ct);

        /// <summary>Creates or replaces the mapping schema (raw JSON body per the Akeneo mapping format).</summary>
        public Task SetAsync(string schemaJson, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(schemaJson);
            return _client.Service.HttpPutAsync(Url, schemaJson, ct);
        }

        /// <summary>Deletes the mapping schema.</summary>
        public Task DeleteAsync(CancellationToken ct = default)
            => FacadePlumbing.DeleteAsync(_client.Service, Url, ct);
    }
}
