using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    public partial class AkeneoContext
    {

        #region Family

        /// <summary>Streams all product families, following HAL pagination automatically.</summary>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<Family> StreamFamiliesAsync(string? search = null, bool withCount = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<Family>(_service, "/api/rest/v1/families", SearchPageQuery(search, withCount), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all product families as a materialised list.</summary>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="Family"/> objects.</returns>
        public Task<List<Family>> GetFamilyListFullAsync(string? search = null, bool withCount = false, CancellationToken ct = default)
            => StreamFamiliesAsync(search, withCount, ct).ToListAsync(ct);

        /// <summary>Returns a single page of product families.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="FamilyList"/> with HAL navigation links.</returns>
        public Task<FamilyList> GetFamilyListAsync(int page = 1, int limit = 100, string? search = null, bool withCount = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetFamilyListAsync(SearchPageQuery(search, withCount, page, limit), ct);
        }

        /// <summary>Returns a family page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="FamilyList"/> with HAL navigation links.</returns>
        public async Task<FamilyList> GetFamilyListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/families";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<Family>(responseString, url);

            return new FamilyList { Links = links, Families = items };
        }

        /// <summary>Returns a single family by its code.</summary>
        /// <param name="familyCode">The family code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="Family"/>.</returns>
        public Task<Family> GetFamilyAsync(string familyCode, CancellationToken ct = default)
            => Client.Families[familyCode].GetAsync(ct);

        /// <summary>Creates or updates a product family via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="family">The family to create or update. <see cref="Family.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="Family"/> as returned by the API.</returns>
        public Task<Family> CreateOrUpdateFamilyAsync(Family family, CancellationToken ct = default)
            => Client.Families.UpsertAsync(family, ct);

        /// <summary>Creates a new product family via HTTP POST and returns the created entity.</summary>
        /// <param name="family">The family to create.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created <see cref="Family"/>.</returns>
        public Task<Family> CreateFamilyAsync(Family family, CancellationToken ct = default)
            => Client.Families.CreateAsync(family, ct);

        #endregion

        #region Family Variant

        /// <summary>Streams all variants of a given product family, following HAL pagination automatically.</summary>
        /// <param name="familyCode">The family code whose variants to enumerate.</param>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<FamilyVariant> StreamFamilyVariantsAsync(string familyCode, bool withCount = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<FamilyVariant>(_service,
                $"/api/rest/v1/families/{Uri.EscapeDataString(familyCode)}/variants",
                PageQuery(withCount), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all variants of a given product family as a materialised list.</summary>
        /// <param name="familyCode">The family code.</param>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="FamilyVariant"/> objects.</returns>
        public Task<List<FamilyVariant>> GetFamilyVariantListFullAsync(string familyCode, bool withCount = false, CancellationToken ct = default)
            => StreamFamilyVariantsAsync(familyCode, withCount, ct).ToListAsync(ct);

        /// <summary>Returns a single page of variants for a given family.</summary>
        /// <param name="familyCode">The family code.</param>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="FamilyVariantList"/> with HAL navigation links.</returns>
        public Task<FamilyVariantList> GetFamilyVariantListAsync(string familyCode, int page = 1, int limit = 100, bool withCount = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetFamilyVariantListAsync(familyCode, PageQuery(withCount, page, limit), ct);
        }

        /// <summary>Returns a family variant page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="familyCode">The family code.</param>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="FamilyVariantList"/> with HAL navigation links.</returns>
        public async Task<FamilyVariantList> GetFamilyVariantListAsync(string familyCode, Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/families/{Uri.EscapeDataString(familyCode)}/variants";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<FamilyVariant>(responseString, url);

            return new FamilyVariantList { Links = links, FamilyVariants = items };
        }

        /// <summary>Returns a single family variant by its code.</summary>
        /// <param name="familyCode">The family code.</param>
        /// <param name="code">The variant code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="FamilyVariant"/>.</returns>
        public Task<FamilyVariant> GetFamilyVariantAsync(string familyCode, string code, CancellationToken ct = default)
            => Client.Families[familyCode].Variants[code].GetAsync(ct);

        /// <summary>Creates or updates a family variant via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="familyCode">The family code.</param>
        /// <param name="variant">The variant to create or update. <see cref="FamilyVariant.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="FamilyVariant"/> as returned by the API.</returns>
        public Task<FamilyVariant> CreateOrUpdateFamilyVariantAsync(string familyCode, FamilyVariant variant, CancellationToken ct = default)
            => Client.Families[familyCode].Variants.UpsertAsync(variant, ct);

        /// <summary>Creates a new family variant via HTTP POST and returns the created entity.</summary>
        /// <param name="familyCode">The family code to create the variant under.</param>
        /// <param name="variant">The variant to create.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created <see cref="FamilyVariant"/>.</returns>
        public Task<FamilyVariant> CreateFamilyVariantAsync(string familyCode, FamilyVariant variant, CancellationToken ct = default)
            => Client.Families[familyCode].Variants.CreateAsync(variant, ct);

        #endregion

    }
}
