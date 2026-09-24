using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    public partial class AkeneoContext
    {

        #region Attribute

        /// <summary>Streams all attributes from the Akeneo catalog one at a time, following HAL pagination automatically.</summary>
        /// <param name="search">Optional JSON-encoded Akeneo search filter.</param>
        /// <param name="withCount">When <c>true</c>, the response includes the total item count.</param>
        /// <param name="withTableSelectOptions">When <c>true</c>, table attribute select options are included.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<AkeneoAttribute> StreamAttributesAsync(string? search = null, bool withCount = false, bool withTableSelectOptions = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<AkeneoAttribute>(_service, "/api/rest/v1/attributes",
                AttributeQueryParams(search, withCount, withTableSelectOptions), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all attributes as a materialised list by exhausting <see cref="StreamAttributesAsync"/>.</summary>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withCount">Include total count in API response.</param>
        /// <param name="withTableSelectOptions">Include table attribute select options.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="AkeneoAttribute"/> objects.</returns>
        public Task<List<AkeneoAttribute>> GetAttributeListFullAsync(string? search = null, bool withCount = false, bool withTableSelectOptions = false, CancellationToken ct = default)
            => StreamAttributesAsync(search, withCount, withTableSelectOptions, ct).ToListAsync(ct);

        /// <summary>Returns a single page of attributes.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withCount">Include total count in API response.</param>
        /// <param name="withTableSelectOptions">Include table attribute select options.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="AttributeList"/> with HAL navigation links.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="page"/> or <paramref name="limit"/> is out of range.</exception>
        public Task<AttributeList> GetAttributeListAsync(int page = 1, int limit = 100, string? search = null, bool withCount = false, bool withTableSelectOptions = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetAttributeListAsync(AttributeQueryParams(search, withCount, withTableSelectOptions, page, limit), ct);
        }

        /// <summary>Returns an attribute page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="AttributeList"/> with HAL navigation links.</returns>
        public async Task<AttributeList> GetAttributeListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/attributes";

            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<AkeneoAttribute>(responseString, url);

            return new AttributeList { Links = links, Attributes = items };
        }

        /// <summary>Returns a single attribute by its code.</summary>
        /// <param name="attributeCode">The Akeneo attribute code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="AkeneoAttribute"/>.</returns>
        public Task<AkeneoAttribute> GetAttributeAsync(string attributeCode, CancellationToken ct = default)
            => Client.Attributes[attributeCode].GetAsync(ct);

        /// <summary>Creates or updates an attribute via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="attribute">The attribute to create or update. <see cref="AkeneoAttribute.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="AkeneoAttribute"/> as returned by the API.</returns>
        public Task<AkeneoAttribute> CreateOrUpdateAttributeAsync(AkeneoAttribute attribute, CancellationToken ct = default)
            => Client.Attributes.UpsertAsync(attribute, ct);

        /// <summary>Creates a new attribute via HTTP POST and returns the created entity.</summary>
        /// <param name="attribute">The attribute to create.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created <see cref="AkeneoAttribute"/>.</returns>
        public Task<AkeneoAttribute> CreateAttributeAsync(AkeneoAttribute attribute, CancellationToken ct = default)
            => Client.Attributes.CreateAsync(attribute, ct);

        private static Dictionary<string, string> AttributeQueryParams(string? search, bool withCount, bool withTableSelectOptions, int page = 1, int limit = 100)
        {
            var query = SearchPageQuery(search, withCount, page, limit);
            query["with_table_select_options"] = withTableSelectOptions ? "true" : "false";
            return query;
        }

        #endregion

        #region Attribute option

        /// <summary>Streams all options for a given attribute, following HAL pagination automatically.</summary>
        /// <param name="attributeCode">The attribute whose options to enumerate.</param>
        /// <param name="withCount">When <c>true</c>, the response includes the total item count.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<AttributeOption> StreamAttributeOptionsAsync(string attributeCode, bool withCount = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<AttributeOption>(_service,
                $"/api/rest/v1/attributes/{Uri.EscapeDataString(attributeCode)}/options",
                PageQuery(withCount), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all options for a given attribute as a materialised list.</summary>
        /// <param name="attributeCode">The attribute code.</param>
        /// <param name="withCount">Include total count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="AttributeOption"/> objects.</returns>
        public Task<List<AttributeOption>> GetAttributeOptionListFullAsync(string attributeCode, bool withCount = false, CancellationToken ct = default)
            => StreamAttributeOptionsAsync(attributeCode, withCount, ct).ToListAsync(ct);

        /// <summary>Returns a single page of options for a given attribute.</summary>
        /// <param name="attributeCode">The attribute code.</param>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="withCount">Include total count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="AttributeOptionList"/> with HAL navigation links.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="page"/> or <paramref name="limit"/> is out of range.</exception>
        public Task<AttributeOptionList> GetAttributeOptionListAsync(string attributeCode, int page = 1, int limit = 100, bool withCount = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetAttributeOptionListAsync(attributeCode, PageQuery(withCount, page, limit), ct);
        }

        /// <summary>Returns an attribute option page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="attributeCode">The attribute code.</param>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="AttributeOptionList"/> with HAL navigation links.</returns>
        public async Task<AttributeOptionList> GetAttributeOptionListAsync(string attributeCode, Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/attributes/{Uri.EscapeDataString(attributeCode)}/options";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<AttributeOption>(responseString, url);

            return new AttributeOptionList { Links = links, AttributeOptions = items };
        }

        /// <summary>Returns a single attribute option by its code.</summary>
        /// <param name="attributeCode">The attribute code.</param>
        /// <param name="attributeOptionCode">The option code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="AttributeOption"/>.</returns>
        public Task<AttributeOption> GetAttributeOptionAsync(string attributeCode, string attributeOptionCode, CancellationToken ct = default)
            => Client.Attributes[attributeCode].Options[attributeOptionCode].GetAsync(ct);

        /// <summary>Creates or updates an attribute option via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="attributeCode">The attribute code.</param>
        /// <param name="attributeOption">The option to create or update. <see cref="AttributeOption.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="AttributeOption"/> as returned by the API.</returns>
        public Task<AttributeOption> CreateOrUpdateAttributeOptionAsync(string attributeCode, AttributeOption attributeOption, CancellationToken ct = default)
            => Client.Attributes[attributeCode].Options.UpsertAsync(attributeOption, ct);

        /// <summary>Creates a new attribute option via HTTP POST and returns the created entity.</summary>
        /// <param name="attributeCode">The attribute code.</param>
        /// <param name="attributeOption">The option to create.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created <see cref="AttributeOption"/>.</returns>
        public Task<AttributeOption> CreateAttributeOptionAsync(string attributeCode, AttributeOption attributeOption, CancellationToken ct = default)
            => Client.Attributes[attributeCode].Options.CreateAsync(attributeOption, ct);

        #endregion

        #region Attribute group

        /// <summary>Streams all attribute groups, following HAL pagination automatically.</summary>
        /// <param name="search">Optional JSON-encoded Akeneo search filter.</param>
        /// <param name="withCount">When <c>true</c>, the response includes the total item count.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<AttributeGroup> StreamAttributeGroupsAsync(string? search = null, bool withCount = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<AttributeGroup>(_service, "/api/rest/v1/attribute-groups",
                SearchPageQuery(search, withCount), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all attribute groups as a materialised list.</summary>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withCount">Include total count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="AttributeGroup"/> objects.</returns>
        public Task<List<AttributeGroup>> GetAttributeGroupListFullAsync(string? search = null, bool withCount = false, CancellationToken ct = default)
            => StreamAttributeGroupsAsync(search, withCount, ct).ToListAsync(ct);

        /// <summary>Returns a single page of attribute groups.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withCount">Include total count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="AttributeGroupList"/> with HAL navigation links.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="page"/> or <paramref name="limit"/> is out of range.</exception>
        public Task<AttributeGroupList> GetAttributeGroupListAsync(int page = 1, int limit = 100, string? search = null, bool withCount = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetAttributeGroupListAsync(SearchPageQuery(search, withCount, page, limit), ct);
        }

        /// <summary>Returns an attribute group page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="AttributeGroupList"/> with HAL navigation links.</returns>
        public async Task<AttributeGroupList> GetAttributeGroupListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/attribute-groups";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<AttributeGroup>(responseString, url);

            return new AttributeGroupList { Links = links, AttributeGroups = items };
        }

        /// <summary>Returns a single attribute group by its code.</summary>
        /// <param name="code">The attribute group code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="AttributeGroup"/>.</returns>
        public Task<AttributeGroup> GetAttributeGroupAsync(string code, CancellationToken ct = default)
            => Client.Attributes.Groups[code].GetAsync(ct);

        /// <summary>Creates or updates an attribute group via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="attributeGroup">The group to create or update. <see cref="AttributeGroup.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="AttributeGroup"/> as returned by the API.</returns>
        public Task<AttributeGroup> CreateOrUpdateAttributeGroupAsync(AttributeGroup attributeGroup, CancellationToken ct = default)
            => Client.Attributes.Groups.UpsertAsync(attributeGroup, ct);

        /// <summary>Creates a new attribute group via HTTP POST and returns the created entity.</summary>
        /// <param name="attributeGroup">The group to create.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created <see cref="AttributeGroup"/>.</returns>
        public Task<AttributeGroup> CreateAttributeGroupAsync(AttributeGroup attributeGroup, CancellationToken ct = default)
            => Client.Attributes.Groups.CreateAsync(attributeGroup, ct);

        #endregion

    }
}
