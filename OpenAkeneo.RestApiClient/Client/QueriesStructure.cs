namespace OpenAkeneo.RestApiClient
{
    /// <summary>Query record for plain paginated listings (channels, locales, currencies, groups, options, association types).</summary>
    public sealed record ListQuery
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

    /// <summary>Query record for attribute listings.</summary>
    public sealed record AttributeQuery
    {
        /// <summary>Raw Akeneo search filter JSON.</summary>
        public string? Search { get; init; }

        /// <summary>Requests the total item count.</summary>
        public bool WithCount { get; init; }

        /// <summary>Includes select options for table attributes.</summary>
        public bool WithTableSelectOptions { get; init; }

        /// <summary>Items per page (1–100).</summary>
        public int PageSize { get; init; } = 100;

        internal Dictionary<string, string> ToParameters()
        {
            AkeneoContextHelpers.ValidateLimit(PageSize);
            var p = new Dictionary<string, string>
            {
                ["limit"] = PageSize.ToString(),
                ["with_count"] = WithCount ? "true" : "false",
                ["with_table_select_options"] = WithTableSelectOptions ? "true" : "false"
            };
            if (!string.IsNullOrEmpty(Search)) p["search"] = Search;
            return p;
        }
    }

    /// <summary>Query record for family and attribute-group listings.</summary>
    public sealed record SearchListQuery
    {
        /// <summary>Raw Akeneo search filter JSON.</summary>
        public string? Search { get; init; }

        /// <summary>Requests the total item count.</summary>
        public bool WithCount { get; init; }

        /// <summary>Items per page (1–100).</summary>
        public int PageSize { get; init; } = 100;

        internal Dictionary<string, string> ToParameters()
        {
            AkeneoContextHelpers.ValidateLimit(PageSize);
            var p = new Dictionary<string, string>
            {
                ["limit"] = PageSize.ToString(),
                ["with_count"] = WithCount ? "true" : "false"
            };
            if (!string.IsNullOrEmpty(Search)) p["search"] = Search;
            return p;
        }
    }

    /// <summary>Query record for category listings.</summary>
    public sealed record CategoryQuery
    {
        /// <summary>Raw Akeneo search filter JSON.</summary>
        public string? Search { get; init; }

        /// <summary>Requests the total item count.</summary>
        public bool WithCount { get; init; }

        /// <summary>Includes each category's position within its tree.</summary>
        public bool WithPosition { get; init; }

        /// <summary>Includes enriched-category attribute values.</summary>
        public bool WithEnrichedAttributes { get; init; }

        /// <summary>Items per page (1–100).</summary>
        public int PageSize { get; init; } = 100;

        internal Dictionary<string, string> ToParameters()
        {
            AkeneoContextHelpers.ValidateLimit(PageSize);
            var p = new Dictionary<string, string>
            {
                ["limit"] = PageSize.ToString(),
                ["with_count"] = WithCount ? "true" : "false",
                ["with_position"] = WithPosition ? "true" : "false",
                ["with_enriched_attributes"] = WithEnrichedAttributes ? "true" : "false"
            };
            if (!string.IsNullOrEmpty(Search)) p["search"] = Search;
            return p;
        }
    }

    /// <summary>Query record for reference-entity record listings (keyset pagination).</summary>
    public sealed record RecordQuery
    {
        /// <summary>Raw Akeneo search filter JSON.</summary>
        public string? Search { get; init; }

        /// <summary>Channel filter for scopable record values.</summary>
        public string? Channel { get; init; }

        /// <summary>Restricts returned values to these locale codes.</summary>
        public IReadOnlyList<string>? Locales { get; init; }

        internal Dictionary<string, string> ToParameters()
        {
            var p = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(Search)) p["search"] = Search;
            if (!string.IsNullOrEmpty(Channel)) p["channel"] = Channel;
            if (Locales is { Count: > 0 }) p["locales"] = string.Join(",", Locales);
            return p;
        }
    }

    /// <summary>Query record for asset listings (keyset pagination).</summary>
    public sealed record AssetQuery
    {
        /// <summary>Raw Akeneo search filter JSON.</summary>
        public string? Search { get; init; }

        /// <summary>Items per request (1–100).</summary>
        public int PageSize { get; init; } = 100;

        internal Dictionary<string, string> ToParameters()
        {
            AkeneoContextHelpers.ValidateLimit(PageSize);
            var p = new Dictionary<string, string> { ["limit"] = PageSize.ToString() };
            if (!string.IsNullOrEmpty(Search)) p["search"] = Search;
            return p;
        }
    }

    /// <summary>Query record for workflow task listings.</summary>
    public sealed record WorkflowTaskQuery
    {
        /// <summary>Raw Akeneo search filter JSON.</summary>
        public string? Search { get; init; }

        /// <summary>Includes attribute values in the response.</summary>
        public bool WithAttributes { get; init; }

        /// <summary>Items per page (1–100).</summary>
        public int PageSize { get; init; } = 100;

        internal Dictionary<string, string> ToParameters()
        {
            AkeneoContextHelpers.ValidateLimit(PageSize);
            var p = new Dictionary<string, string>
            {
                ["limit"] = PageSize.ToString(),
                ["with_attributes"] = WithAttributes ? "true" : "false"
            };
            if (!string.IsNullOrEmpty(Search)) p["search"] = Search;
            return p;
        }
    }

    /// <summary>Query record for rule-definition listings.</summary>
    public sealed record RuleQuery
    {
        /// <summary>Requests the total item count.</summary>
        public bool WithCount { get; init; }

        /// <summary>Filters by rule codes.</summary>
        public IReadOnlyList<string>? Codes { get; init; }

        /// <summary>Filters by rule type.</summary>
        public string? Type { get; init; }

        /// <summary>Filters by execution type.</summary>
        public string? ExecutionType { get; init; }

        /// <summary>Filters by enabled state.</summary>
        public bool? Enabled { get; init; }

        /// <summary>Items per page (1–100).</summary>
        public int PageSize { get; init; } = 100;

        internal Dictionary<string, string> ToParameters()
        {
            AkeneoContextHelpers.ValidateLimit(PageSize);
            var p = new Dictionary<string, string>
            {
                ["limit"] = PageSize.ToString(),
                ["with_count"] = WithCount ? "true" : "false"
            };
            if (Codes is { Count: > 0 }) p["codes"] = string.Join(",", Codes);
            if (!string.IsNullOrEmpty(Type)) p["type"] = Type;
            if (!string.IsNullOrEmpty(ExecutionType)) p["execution_type"] = ExecutionType;
            if (Enabled is { } enabled) p["enabled"] = enabled ? "true" : "false";
            return p;
        }
    }
}
