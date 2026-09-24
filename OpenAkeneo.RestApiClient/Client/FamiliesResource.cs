using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>Product families and their variants (<c>this[code].Variants</c>).</summary>
    public sealed class FamiliesResource
    {
        private const string Path = "/api/rest/v1/families";

        private readonly AkeneoClient _client;

        internal FamiliesResource(AkeneoClient client) => _client = client;

        /// <summary>A handle on one family by its code.</summary>
        public FamilyHandle this[string code]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(code);
                return new FamilyHandle(_client, code);
            }
        }

        /// <summary>Returns one page of families; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<Family>> ListAsync(SearchListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new SearchListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<Family>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all matching families lazily across all pages.</summary>
        public IAsyncEnumerable<Family> StreamAsync(SearchListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new SearchListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<Family>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Creates or updates one family (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<Family> UpsertAsync(Family family, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(family);
            ArgumentException.ThrowIfNullOrEmpty(family.Code);
            var url = $"{Path}/{Uri.EscapeDataString(family.Code)}";
            return FacadePlumbing.UpsertAsync(_client.Service, url, JsonSerializer.Serialize(family),
                ct2 => FacadePlumbing.GetAsync<Family>(_client.Service, url, ct2), ct);
        }

        /// <summary>Creates or updates many families in one HTTP call per 100 items.</summary>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<Family> families, CancellationToken ct = default)
            => new(await BulkOperations.UpsertNdjsonAsync(_client.Service, Path, families, ct).ConfigureAwait(false));

        /// <summary>Creates a new family via POST (fails with 422 if it already exists).</summary>
        public async Task<Family> CreateAsync(Family family, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(family);
            ArgumentException.ThrowIfNullOrEmpty(family.Code);
            await _client.Service.HttpPostAsync(Path, JsonSerializer.Serialize(family), ct).ConfigureAwait(false);
            return await FacadePlumbing.GetAsync<Family>(_client.Service, $"{Path}/{Uri.EscapeDataString(family.Code)}", ct).ConfigureAwait(false);
        }
    }

    /// <summary>One family by code, with its variants.</summary>
    public readonly struct FamilyHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _code;

        internal FamilyHandle(AkeneoClient client, string code)
        {
            _client = client;
            _code = code;
        }

        private string Url => $"/api/rest/v1/families/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the family; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<Family> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<Family>(_client.Service, Url, ct);

        /// <summary>Fetches the family, or <c>null</c> when it does not exist.</summary>
        public Task<Family?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<Family>(_client.Service, Url, ct);

        /// <summary>The variants (variation-axis definitions) of this family.</summary>
        public FamilyVariantsAccessor Variants => new(_client, _code);
    }

    /// <summary>The variants of one family.</summary>
    public readonly struct FamilyVariantsAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _familyCode;

        internal FamilyVariantsAccessor(AkeneoClient client, string familyCode)
        {
            _client = client;
            _familyCode = familyCode;
        }

        private string Path => $"/api/rest/v1/families/{Uri.EscapeDataString(_familyCode)}/variants";

        /// <summary>A handle on one family variant by its code.</summary>
        public FamilyVariantHandle this[string code] => new(_client, _familyCode, code);

        /// <summary>Returns one page of variants; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<FamilyVariant>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<FamilyVariant>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all variants lazily across all pages.</summary>
        public IAsyncEnumerable<FamilyVariant> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<FamilyVariant>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Creates or updates one variant (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<FamilyVariant> UpsertAsync(FamilyVariant variant, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(variant);
            ArgumentException.ThrowIfNullOrEmpty(variant.Code);
            var url = $"{Path}/{Uri.EscapeDataString(variant.Code)}";
            var service = _client.Service;
            return FacadePlumbing.UpsertAsync(service, url, JsonSerializer.Serialize(variant),
                ct2 => FacadePlumbing.GetAsync<FamilyVariant>(service, url, ct2), ct);
        }

        /// <summary>Creates or updates many variants in one HTTP call per 100 items.</summary>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<FamilyVariant> variants, CancellationToken ct = default)
            => new(await BulkOperations.UpsertNdjsonAsync(_client.Service, Path, variants, ct).ConfigureAwait(false));

        /// <summary>Creates a new variant via POST (fails with 422 if it already exists).</summary>
        public async Task<FamilyVariant> CreateAsync(FamilyVariant variant, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(variant);
            ArgumentException.ThrowIfNullOrEmpty(variant.Code);
            await _client.Service.HttpPostAsync(Path, JsonSerializer.Serialize(variant), ct).ConfigureAwait(false);
            return await FacadePlumbing.GetAsync<FamilyVariant>(_client.Service, $"{Path}/{Uri.EscapeDataString(variant.Code)}", ct).ConfigureAwait(false);
        }
    }

    /// <summary>One family variant by code.</summary>
    public readonly struct FamilyVariantHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _familyCode;
        private readonly string _code;

        internal FamilyVariantHandle(AkeneoClient client, string familyCode, string code)
        {
            _client = client;
            _familyCode = familyCode;
            _code = code;
        }

        private string Url => $"/api/rest/v1/families/{Uri.EscapeDataString(_familyCode)}/variants/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the variant; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<FamilyVariant> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<FamilyVariant>(_client.Service, Url, ct);

        /// <summary>Fetches the variant, or <c>null</c> when it does not exist.</summary>
        public Task<FamilyVariant?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<FamilyVariant>(_client.Service, Url, ct);
    }
}
