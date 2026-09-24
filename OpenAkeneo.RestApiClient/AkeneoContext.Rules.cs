using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    public partial class AkeneoContext
    {

        #region Rule definitions

        /// <summary>Streams all rule definitions, following HAL pagination automatically.</summary>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<RuleDefinition> StreamRuleDefinitionsAsync(CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<RuleDefinition>(_service, "/api/rest/v1/rule-definitions", PageQuery(false), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all rule definitions as a materialised list.</summary>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="RuleDefinition"/> objects.</returns>
        public Task<List<RuleDefinition>> GetRuleDefinitionListFullAsync(CancellationToken ct = default)
            => StreamRuleDefinitionsAsync(ct).ToListAsync(ct);

        /// <summary>Returns a single page of rule definitions.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="withCount">Include total count in the API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="RuleDefinitionList"/> with HAL navigation links.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="page"/> or <paramref name="limit"/> is out of range.</exception>
        public Task<RuleDefinitionList> GetRuleDefinitionListAsync(int page = 1, int limit = 100, bool withCount = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetRuleDefinitionListAsync(PageQuery(withCount, page, limit), ct);
        }

        /// <summary>Returns a rule definition page using an arbitrary set of pre-built query parameters
        /// (the endpoint also supports <c>codes</c>, <c>type</c>, <c>execution_type</c> and <c>enabled</c> filters).</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="RuleDefinitionList"/> with HAL navigation links.</returns>
        public async Task<RuleDefinitionList> GetRuleDefinitionListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/rule-definitions";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<RuleDefinition>(responseString, url);

            return new RuleDefinitionList { Links = links, RuleDefinitions = items };
        }

        /// <summary>Returns a single rule definition by its code.</summary>
        /// <param name="code">The rule code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="RuleDefinition"/>.</returns>
        public Task<RuleDefinition> GetRuleDefinitionAsync(string code, CancellationToken ct = default)
            => Client.Rules[code].GetAsync(ct);

        /// <summary>Creates or replaces a rule definition via HTTP PUT then returns the refreshed entity.</summary>
        /// <param name="rule">The rule to create or replace. <see cref="RuleDefinition.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The stored <see cref="RuleDefinition"/> as returned by the API.</returns>
        public Task<RuleDefinition> CreateOrReplaceRuleDefinitionAsync(RuleDefinition rule, CancellationToken ct = default)
            => Client.Rules.UpsertAsync(rule, ct);

        #endregion

    }
}
