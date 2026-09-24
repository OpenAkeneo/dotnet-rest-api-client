namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// Query record for product and product-model listings, covering every parameter the
    /// Akeneo spec defines for the list endpoints. New spec parameters are added here without
    /// breaking callers. Pagination is handled by the client — never set page/cursor values.
    /// </summary>
    public sealed record ProductQuery
    {
        /// <summary>Raw Akeneo search filter JSON, e.g. <c>{"enabled":[{"operator":"=","value":true}]}</c>.</summary>
        public string? Search { get; init; }

        /// <summary>Channel scope: filters values and completeness to this channel.</summary>
        public string? Scope { get; init; }

        /// <summary>Restricts returned values to these locale codes.</summary>
        public IReadOnlyList<string>? Locales { get; init; }

        /// <summary>Restricts returned values to these attribute codes.</summary>
        public IReadOnlyList<string>? Attributes { get; init; }

        /// <summary>Channel used when the search filter needs a scope (<c>search_scope</c>).</summary>
        public string? SearchScope { get; init; }

        /// <summary>Locale used when the search filter needs a locale (<c>search_locale</c>).</summary>
        public string? SearchLocale { get; init; }

        /// <summary>Converts metric values into the channel's conversion units.</summary>
        public bool ConvertMeasurements { get; init; }

        /// <summary>Requests the total item count (populates <see cref="Page{T}.TotalCount"/>; may cost server time on large catalogs).</summary>
        public bool WithCount { get; init; }

        /// <summary>Enriches select/multiselect values with option labels (<c>linked_data</c>).</summary>
        public bool WithAttributeOptions { get; init; }

        /// <summary>Populates <c>linked_data</c> on asset_collection values with CDN share links.</summary>
        public bool WithAssetShareLinks { get; init; }

        /// <summary>Restricts asset_collection values to enabled assets.</summary>
        public bool WithEnabledAssetsOnly { get; init; }

        /// <summary>Includes quality scores per channel/locale.</summary>
        public bool WithQualityScores { get; init; }

        /// <summary>Includes completeness percentages per channel/locale (products only).</summary>
        public bool WithCompletenesses { get; init; }

        /// <summary>Includes the root parent model code (variant products only).</summary>
        public bool WithRootParent { get; init; }

        /// <summary>Includes workflow execution statuses (Enterprise workflow feature).</summary>
        public bool WithWorkflowExecutionStatuses { get; init; }

        /// <summary>Items per page/request (1–100).</summary>
        public int PageSize { get; init; } = 100;

        internal Dictionary<string, string> ToParameters()
        {
            AkeneoContextHelpers.ValidateLimit(PageSize);
            var p = new Dictionary<string, string> { ["limit"] = PageSize.ToString() };

            if (!string.IsNullOrEmpty(Search)) p["search"] = Search;
            if (!string.IsNullOrEmpty(Scope)) p["scope"] = Scope;
            if (Locales is { Count: > 0 }) p["locales"] = string.Join(",", Locales);
            if (Attributes is { Count: > 0 }) p["attributes"] = string.Join(",", Attributes);
            if (!string.IsNullOrEmpty(SearchScope)) p["search_scope"] = SearchScope;
            if (!string.IsNullOrEmpty(SearchLocale)) p["search_locale"] = SearchLocale;
            if (ConvertMeasurements) p["convert_measurements"] = "true";
            if (WithCount) p["with_count"] = "true";
            if (WithAttributeOptions) p["with_attribute_options"] = "true";
            if (WithAssetShareLinks) p["with_asset_share_links"] = "true";
            if (WithEnabledAssetsOnly) p["with_enabled_assets_only"] = "true";
            if (WithQualityScores) p["with_quality_scores"] = "true";
            if (WithCompletenesses) p["with_completenesses"] = "true";
            if (WithRootParent) p["with_root_parent"] = "true";
            if (WithWorkflowExecutionStatuses) p["with_workflow_execution_statuses"] = "true";

            return p;
        }
    }

    /// <summary>Query record for product media file listings.</summary>
    public sealed record MediaFileQuery
    {
        /// <summary>Requests the total item count (populates <see cref="Page{T}.TotalCount"/>).</summary>
        public bool WithCount { get; init; }

        /// <summary>Items per page (1–100).</summary>
        public int PageSize { get; init; } = 100;

        internal Dictionary<string, string> ToParameters()
        {
            AkeneoContextHelpers.ValidateLimit(PageSize);
            return new Dictionary<string, string>
            {
                ["limit"] = PageSize.ToString(),
                ["with_count"] = WithCount ? "true" : "false"
            };
        }
    }
}
