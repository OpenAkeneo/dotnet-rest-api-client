using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>Product attributes, their options (<c>this[code].Options</c>), and attribute groups (<see cref="Groups"/>).</summary>
    public sealed class AttributesResource
    {
        private const string Path = "/api/rest/v1/attributes";

        private readonly AkeneoClient _client;

        internal AttributesResource(AkeneoClient client)
        {
            _client = client;
            Groups = new AttributeGroupsResource(client);
        }

        /// <summary>Attribute groups — related to attributes, so they share this namespace.</summary>
        public AttributeGroupsResource Groups { get; }

        /// <summary>A handle on one attribute by its code (options via <c>this[code].Options</c>).</summary>
        public AttributeHandle this[string code]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(code);
                return new AttributeHandle(_client, code);
            }
        }

        /// <summary>Returns one page of attributes; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<AkeneoAttribute>> ListAsync(AttributeQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new AttributeQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<AkeneoAttribute>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all matching attributes lazily across all pages.</summary>
        public IAsyncEnumerable<AkeneoAttribute> StreamAsync(AttributeQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new AttributeQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<AkeneoAttribute>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Creates or updates one attribute (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<AkeneoAttribute> UpsertAsync(AkeneoAttribute attribute, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(attribute);
            ArgumentException.ThrowIfNullOrEmpty(attribute.Code);
            var url = $"{Path}/{Uri.EscapeDataString(attribute.Code)}";
            return FacadePlumbing.UpsertAsync(_client.Service, url, JsonSerializer.Serialize(attribute),
                ct2 => FacadePlumbing.GetAsync<AkeneoAttribute>(_client.Service, url, ct2), ct);
        }

        /// <summary>Creates or updates many attributes in one HTTP call per 100 items.</summary>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<AkeneoAttribute> attributes, CancellationToken ct = default)
            => new(await BulkOperations.UpsertNdjsonAsync(_client.Service, Path, attributes, ct).ConfigureAwait(false));

        /// <summary>Creates a new attribute via POST (fails with 422 if it already exists).</summary>
        public async Task<AkeneoAttribute> CreateAsync(AkeneoAttribute attribute, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(attribute);
            ArgumentException.ThrowIfNullOrEmpty(attribute.Code);
            await _client.Service.HttpPostAsync(Path, JsonSerializer.Serialize(attribute), ct).ConfigureAwait(false);
            return await FacadePlumbing.GetAsync<AkeneoAttribute>(_client.Service, $"{Path}/{Uri.EscapeDataString(attribute.Code)}", ct).ConfigureAwait(false);
        }
    }

    /// <summary>One attribute by code, with its options.</summary>
    public readonly struct AttributeHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _code;

        internal AttributeHandle(AkeneoClient client, string code)
        {
            _client = client;
            _code = code;
        }

        private string Url => $"/api/rest/v1/attributes/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the attribute; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<AkeneoAttribute> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<AkeneoAttribute>(_client.Service, Url, ct);

        /// <summary>Fetches the attribute, or <c>null</c> when it does not exist.</summary>
        public Task<AkeneoAttribute?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<AkeneoAttribute>(_client.Service, Url, ct);

        /// <summary>The options of this (select-type) attribute.</summary>
        public AttributeOptionsAccessor Options => new(_client, _code);
    }

    /// <summary>The options of one select-type attribute.</summary>
    public readonly struct AttributeOptionsAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _attributeCode;

        internal AttributeOptionsAccessor(AkeneoClient client, string attributeCode)
        {
            _client = client;
            _attributeCode = attributeCode;
        }

        private string Path => $"/api/rest/v1/attributes/{Uri.EscapeDataString(_attributeCode)}/options";

        /// <summary>A handle on one option by its code.</summary>
        public AttributeOptionHandle this[string code] => new(_client, _attributeCode, code);

        /// <summary>Returns one page of options; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<AttributeOption>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<AttributeOption>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all options lazily across all pages.</summary>
        public IAsyncEnumerable<AttributeOption> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<AttributeOption>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Creates or updates one option (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<AttributeOption> UpsertAsync(AttributeOption option, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(option);
            ArgumentException.ThrowIfNullOrEmpty(option.Code);
            var url = $"{Path}/{Uri.EscapeDataString(option.Code)}";
            var service = _client.Service;
            return FacadePlumbing.UpsertAsync(service, url, JsonSerializer.Serialize(option),
                ct2 => FacadePlumbing.GetAsync<AttributeOption>(service, url, ct2), ct);
        }

        /// <summary>Creates or updates many options in one HTTP call per 100 items.</summary>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<AttributeOption> options, CancellationToken ct = default)
            => new(await BulkOperations.UpsertNdjsonAsync(_client.Service, Path, options, ct).ConfigureAwait(false));

        /// <summary>Creates a new option via POST (fails with 422 if it already exists).</summary>
        public async Task<AttributeOption> CreateAsync(AttributeOption option, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(option);
            ArgumentException.ThrowIfNullOrEmpty(option.Code);
            await _client.Service.HttpPostAsync(Path, JsonSerializer.Serialize(option), ct).ConfigureAwait(false);
            return await FacadePlumbing.GetAsync<AttributeOption>(_client.Service, $"{Path}/{Uri.EscapeDataString(option.Code)}", ct).ConfigureAwait(false);
        }
    }

    /// <summary>One attribute option by code.</summary>
    public readonly struct AttributeOptionHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _attributeCode;
        private readonly string _code;

        internal AttributeOptionHandle(AkeneoClient client, string attributeCode, string code)
        {
            _client = client;
            _attributeCode = attributeCode;
            _code = code;
        }

        private string Url => $"/api/rest/v1/attributes/{Uri.EscapeDataString(_attributeCode)}/options/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the option; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<AttributeOption> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<AttributeOption>(_client.Service, Url, ct);

        /// <summary>Fetches the option, or <c>null</c> when it does not exist.</summary>
        public Task<AttributeOption?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<AttributeOption>(_client.Service, Url, ct);
    }

    /// <summary>Attribute groups.</summary>
    public sealed class AttributeGroupsResource
    {
        private const string Path = "/api/rest/v1/attribute-groups";

        private readonly AkeneoClient _client;

        internal AttributeGroupsResource(AkeneoClient client) => _client = client;

        /// <summary>A handle on one attribute group by its code.</summary>
        public AttributeGroupHandle this[string code]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(code);
                return new AttributeGroupHandle(_client, code);
            }
        }

        /// <summary>Returns one page of attribute groups; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<AttributeGroup>> ListAsync(SearchListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new SearchListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<AttributeGroup>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all attribute groups lazily across all pages.</summary>
        public IAsyncEnumerable<AttributeGroup> StreamAsync(SearchListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new SearchListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<AttributeGroup>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Creates or updates one attribute group (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<AttributeGroup> UpsertAsync(AttributeGroup group, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(group);
            ArgumentException.ThrowIfNullOrEmpty(group.Code);
            var url = $"{Path}/{Uri.EscapeDataString(group.Code)}";
            return FacadePlumbing.UpsertAsync(_client.Service, url, JsonSerializer.Serialize(group),
                ct2 => FacadePlumbing.GetAsync<AttributeGroup>(_client.Service, url, ct2), ct);
        }

        /// <summary>Creates or updates many attribute groups in one HTTP call per 100 items.</summary>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<AttributeGroup> groups, CancellationToken ct = default)
            => new(await BulkOperations.UpsertNdjsonAsync(_client.Service, Path, groups, ct).ConfigureAwait(false));

        /// <summary>Creates a new attribute group via POST (fails with 422 if it already exists).</summary>
        public async Task<AttributeGroup> CreateAsync(AttributeGroup group, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(group);
            ArgumentException.ThrowIfNullOrEmpty(group.Code);
            await _client.Service.HttpPostAsync(Path, JsonSerializer.Serialize(group), ct).ConfigureAwait(false);
            return await FacadePlumbing.GetAsync<AttributeGroup>(_client.Service, $"{Path}/{Uri.EscapeDataString(group.Code)}", ct).ConfigureAwait(false);
        }
    }

    /// <summary>One attribute group by code.</summary>
    public readonly struct AttributeGroupHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _code;

        internal AttributeGroupHandle(AkeneoClient client, string code)
        {
            _client = client;
            _code = code;
        }

        private string Url => $"/api/rest/v1/attribute-groups/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the attribute group; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<AttributeGroup> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<AttributeGroup>(_client.Service, Url, ct);

        /// <summary>Fetches the attribute group, or <c>null</c> when it does not exist.</summary>
        public Task<AttributeGroup?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<AttributeGroup>(_client.Service, Url, ct);
    }
}
