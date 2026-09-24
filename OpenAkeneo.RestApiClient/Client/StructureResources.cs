using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>Channels (sales contexts).</summary>
    public sealed class ChannelsResource
    {
        private const string Path = "/api/rest/v1/channels";

        private readonly AkeneoClient _client;

        internal ChannelsResource(AkeneoClient client) => _client = client;

        /// <summary>A handle on one channel by its code.</summary>
        public ChannelHandle this[string code]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(code);
                return new ChannelHandle(_client, code);
            }
        }

        /// <summary>Returns one page of channels; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<Channel>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<Channel>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all channels lazily across all pages.</summary>
        public IAsyncEnumerable<Channel> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<Channel>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Creates or updates one channel (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<Channel> UpsertAsync(Channel channel, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(channel);
            ArgumentException.ThrowIfNullOrEmpty(channel.Code);
            var url = $"{Path}/{Uri.EscapeDataString(channel.Code)}";
            return FacadePlumbing.UpsertAsync(_client.Service, url, JsonSerializer.Serialize(channel),
                ct2 => FacadePlumbing.GetAsync<Channel>(_client.Service, url, ct2), ct);
        }

        /// <summary>Creates or updates many channels in one HTTP call per 100 items.</summary>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<Channel> channels, CancellationToken ct = default)
            => new(await BulkOperations.UpsertNdjsonAsync(_client.Service, Path, channels, ct).ConfigureAwait(false));

        /// <summary>Creates a new channel via POST (fails with 422 if it already exists).</summary>
        public async Task<Channel> CreateAsync(Channel channel, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(channel);
            ArgumentException.ThrowIfNullOrEmpty(channel.Code);
            await _client.Service.HttpPostAsync(Path, JsonSerializer.Serialize(channel), ct).ConfigureAwait(false);
            return await FacadePlumbing.GetAsync<Channel>(_client.Service, $"{Path}/{Uri.EscapeDataString(channel.Code)}", ct).ConfigureAwait(false);
        }
    }

    /// <summary>One channel by code.</summary>
    public readonly struct ChannelHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _code;

        internal ChannelHandle(AkeneoClient client, string code)
        {
            _client = client;
            _code = code;
        }

        private string Url => $"/api/rest/v1/channels/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the channel; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<Channel> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<Channel>(_client.Service, Url, ct);

        /// <summary>Fetches the channel, or <c>null</c> when it does not exist.</summary>
        public Task<Channel?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<Channel>(_client.Service, Url, ct);
    }

    /// <summary>Locales (read-only in the API).</summary>
    public sealed class LocalesResource
    {
        private const string Path = "/api/rest/v1/locales";

        private readonly AkeneoClient _client;

        internal LocalesResource(AkeneoClient client) => _client = client;

        /// <summary>Fetches one locale by code; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<Locale> GetAsync(string code, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(code);
            return FacadePlumbing.GetAsync<Locale>(_client.Service, $"{Path}/{Uri.EscapeDataString(code)}", ct);
        }

        /// <summary>Returns one page of locales; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<Locale>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<Locale>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all locales lazily across all pages.</summary>
        public IAsyncEnumerable<Locale> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<Locale>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }
    }

    /// <summary>Currencies (read-only in the API).</summary>
    public sealed class CurrenciesResource
    {
        private const string Path = "/api/rest/v1/currencies";

        private readonly AkeneoClient _client;

        internal CurrenciesResource(AkeneoClient client) => _client = client;

        /// <summary>Fetches one currency by code; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<Currency> GetAsync(string code, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(code);
            return FacadePlumbing.GetAsync<Currency>(_client.Service, $"{Path}/{Uri.EscapeDataString(code)}", ct);
        }

        /// <summary>Returns one page of currencies; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<Currency>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<Currency>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all currencies lazily across all pages.</summary>
        public IAsyncEnumerable<Currency> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<Currency>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }
    }

    /// <summary>Measurement families (inherently batch: list all, upsert many).</summary>
    public sealed class MeasurementFamiliesResource
    {
        private const string Path = "/api/rest/v1/measurement-families";

        private readonly AkeneoClient _client;

        internal MeasurementFamiliesResource(AkeneoClient client) => _client = client;

        /// <summary>Returns all measurement families (the endpoint is not paginated).</summary>
        public Task<List<MeasurementFamily>> ListAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<List<MeasurementFamily>>(_client.Service, Path, ct);

        /// <summary>
        /// Creates or updates measurement families. Inspect the per-item results — the endpoint
        /// reports per-family statuses and does not throw for individual rejections.
        /// </summary>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<MeasurementFamily> families, CancellationToken ct = default)
        {
            var body = JsonSerializer.Serialize(families);
            var response = await _client.Service.HttpPatchAsync(Path, body, ct).ConfigureAwait(false);
            var results = AkeneoContextHelpers.DeserializeOrThrow<List<BulkItemResult>>(response, Path);
            for (var i = 0; i < results.Count; i++)
                if (results[i].Line == 0)
                    results[i].Line = i + 1;
            return new BulkResult(results);
        }
    }

    /// <summary>Association types.</summary>
    public sealed class AssociationTypesResource
    {
        private const string Path = "/api/rest/v1/association-types";

        private readonly AkeneoClient _client;

        internal AssociationTypesResource(AkeneoClient client) => _client = client;

        /// <summary>A handle on one association type by its code.</summary>
        public AssociationTypeHandle this[string code]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(code);
                return new AssociationTypeHandle(_client, code);
            }
        }

        /// <summary>Returns one page of association types; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<AssociationType>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<AssociationType>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all association types lazily across all pages.</summary>
        public IAsyncEnumerable<AssociationType> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<AssociationType>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Creates or updates one association type (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<AssociationType> UpsertAsync(AssociationType associationType, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(associationType);
            ArgumentException.ThrowIfNullOrEmpty(associationType.Code);
            var url = $"{Path}/{Uri.EscapeDataString(associationType.Code)}";
            return FacadePlumbing.UpsertAsync(_client.Service, url, JsonSerializer.Serialize(associationType),
                ct2 => FacadePlumbing.GetAsync<AssociationType>(_client.Service, url, ct2), ct);
        }

        /// <summary>Creates or updates many association types in one HTTP call per 100 items.</summary>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<AssociationType> associationTypes, CancellationToken ct = default)
            => new(await BulkOperations.UpsertNdjsonAsync(_client.Service, Path, associationTypes, ct).ConfigureAwait(false));

        /// <summary>Creates a new association type via POST (fails with 422 if it already exists).</summary>
        public async Task<AssociationType> CreateAsync(AssociationType associationType, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(associationType);
            ArgumentException.ThrowIfNullOrEmpty(associationType.Code);
            await _client.Service.HttpPostAsync(Path, JsonSerializer.Serialize(associationType), ct).ConfigureAwait(false);
            return await FacadePlumbing.GetAsync<AssociationType>(_client.Service, $"{Path}/{Uri.EscapeDataString(associationType.Code)}", ct).ConfigureAwait(false);
        }
    }

    /// <summary>One association type by code.</summary>
    public readonly struct AssociationTypeHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _code;

        internal AssociationTypeHandle(AkeneoClient client, string code)
        {
            _client = client;
            _code = code;
        }

        private string Url => $"/api/rest/v1/association-types/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the association type; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<AssociationType> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<AssociationType>(_client.Service, Url, ct);

        /// <summary>Fetches the association type, or <c>null</c> when it does not exist.</summary>
        public Task<AssociationType?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<AssociationType>(_client.Service, Url, ct);
    }
}
