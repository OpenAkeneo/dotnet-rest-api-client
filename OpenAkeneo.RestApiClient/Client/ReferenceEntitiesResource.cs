using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// Reference entities, their attributes/options, records, and media files. All listings in
    /// this domain paginate via <c>search_after</c> cursors. Nothing here is deletable via the API.
    /// </summary>
    public sealed class ReferenceEntitiesResource
    {
        private const string Path = "/api/rest/v1/reference-entities";

        private readonly AkeneoClient _client;

        internal ReferenceEntitiesResource(AkeneoClient client)
        {
            _client = client;
            AllRecords = new AllReferenceEntityRecordsResource(client);
            MediaFiles = new ReferenceEntityMediaFilesResource(client);
        }

        /// <summary>
        /// Records across ALL reference entities (native endpoint <c>GET /reference-entities/records</c>).
        /// Search-index backed and eventually consistent — prefer per-entity <c>Records</c> for read-after-write.
        /// </summary>
        public AllReferenceEntityRecordsResource AllRecords { get; }

        /// <summary>Reference-entity media files (download; upload needs no link target).</summary>
        public ReferenceEntityMediaFilesResource MediaFiles { get; }

        /// <summary>A handle on one reference entity by its code.</summary>
        public ReferenceEntityHandle this[string code]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(code);
                return new ReferenceEntityHandle(_client, code);
            }
        }

        /// <summary>Returns one page of reference entities; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<ReferenceEntity>> ListAsync(CancellationToken ct = default)
            => FacadePlumbing.GetPageAsync<ReferenceEntity>(_client.Service, Path, new Dictionary<string, string>(), PaginationStrategy.SearchAfter, ct);

        /// <summary>Streams all reference entities lazily.</summary>
        public IAsyncEnumerable<ReferenceEntity> StreamAsync(CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<ReferenceEntity>(_client.Service, Path, new Dictionary<string, string>(), PaginationStrategy.SearchAfter, ct);

        /// <summary>Creates or updates one reference entity (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<ReferenceEntity> UpsertAsync(ReferenceEntity entity, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentException.ThrowIfNullOrEmpty(entity.Code);
            var url = $"{Path}/{Uri.EscapeDataString(entity.Code)}";
            return FacadePlumbing.UpsertAsync(_client.Service, url, JsonSerializer.Serialize(entity),
                ct2 => FacadePlumbing.GetAsync<ReferenceEntity>(_client.Service, url, ct2), ct);
        }
    }

    /// <summary>One reference entity by code, with attributes and records.</summary>
    public readonly struct ReferenceEntityHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _code;

        internal ReferenceEntityHandle(AkeneoClient client, string code)
        {
            _client = client;
            _code = code;
        }

        private string Url => $"/api/rest/v1/reference-entities/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the reference entity; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<ReferenceEntity> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ReferenceEntity>(_client.Service, Url, ct);

        /// <summary>Fetches the reference entity, or <c>null</c> when it does not exist.</summary>
        public Task<ReferenceEntity?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<ReferenceEntity>(_client.Service, Url, ct);

        /// <summary>The attributes of this reference entity.</summary>
        public ReferenceEntityAttributesAccessor Attributes => new(_client, _code);

        /// <summary>The records of this reference entity (strongly consistent — prefer over <c>AllRecords</c> for read-after-write).</summary>
        public ReferenceEntityRecordsAccessor Records => new(_client, _code);
    }

    /// <summary>The attributes of one reference entity.</summary>
    public readonly struct ReferenceEntityAttributesAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _entityCode;

        internal ReferenceEntityAttributesAccessor(AkeneoClient client, string entityCode)
        {
            _client = client;
            _entityCode = entityCode;
        }

        private string Path => $"/api/rest/v1/reference-entities/{Uri.EscapeDataString(_entityCode)}/attributes";

        /// <summary>A handle on one attribute by its code.</summary>
        public ReferenceEntityAttributeHandle this[string code] => new(_client, _entityCode, code);

        /// <summary>Returns all attributes (the endpoint is not paginated).</summary>
        public Task<ReferenceEntityAttributeList> ListAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ReferenceEntityAttributeList>(_client.Service, Path, ct);

        /// <summary>Creates or updates one attribute (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<ReferenceEntityAttribute> UpsertAsync(ReferenceEntityAttribute attribute, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(attribute);
            ArgumentException.ThrowIfNullOrEmpty(attribute.Code);
            var url = $"{Path}/{Uri.EscapeDataString(attribute.Code)}";
            var service = _client.Service;
            return FacadePlumbing.UpsertAsync(service, url, JsonSerializer.Serialize(attribute),
                ct2 => FacadePlumbing.GetAsync<ReferenceEntityAttribute>(service, url, ct2), ct);
        }
    }

    /// <summary>One reference-entity attribute, with its options.</summary>
    public readonly struct ReferenceEntityAttributeHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _entityCode;
        private readonly string _code;

        internal ReferenceEntityAttributeHandle(AkeneoClient client, string entityCode, string code)
        {
            _client = client;
            _entityCode = entityCode;
            _code = code;
        }

        private string Url => $"/api/rest/v1/reference-entities/{Uri.EscapeDataString(_entityCode)}/attributes/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the attribute; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<ReferenceEntityAttribute> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ReferenceEntityAttribute>(_client.Service, Url, ct);

        /// <summary>Fetches the attribute, or <c>null</c> when it does not exist.</summary>
        public Task<ReferenceEntityAttribute?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<ReferenceEntityAttribute>(_client.Service, Url, ct);

        /// <summary>The options of this (single/multiple-option) attribute.</summary>
        public ReferenceEntityAttributeOptionsAccessor Options => new(_client, _entityCode, _code);
    }

    /// <summary>The options of one reference-entity attribute.</summary>
    public readonly struct ReferenceEntityAttributeOptionsAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _entityCode;
        private readonly string _attributeCode;

        internal ReferenceEntityAttributeOptionsAccessor(AkeneoClient client, string entityCode, string attributeCode)
        {
            _client = client;
            _entityCode = entityCode;
            _attributeCode = attributeCode;
        }

        private string Path => $"/api/rest/v1/reference-entities/{Uri.EscapeDataString(_entityCode)}/attributes/{Uri.EscapeDataString(_attributeCode)}/options";

        /// <summary>Returns all options (the endpoint is not paginated).</summary>
        public Task<ReferenceEntityAttributeOptionList> ListAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ReferenceEntityAttributeOptionList>(_client.Service, Path, ct);

        /// <summary>Fetches one option by code; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<ReferenceEntityAttributeOption> GetAsync(string code, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(code);
            return FacadePlumbing.GetAsync<ReferenceEntityAttributeOption>(_client.Service, $"{Path}/{Uri.EscapeDataString(code)}", ct);
        }

        /// <summary>Creates or updates one option (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<ReferenceEntityAttributeOption> UpsertAsync(ReferenceEntityAttributeOption option, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(option);
            ArgumentException.ThrowIfNullOrEmpty(option.Code);
            var url = $"{Path}/{Uri.EscapeDataString(option.Code)}";
            var service = _client.Service;
            return FacadePlumbing.UpsertAsync(service, url, JsonSerializer.Serialize(option),
                ct2 => FacadePlumbing.GetAsync<ReferenceEntityAttributeOption>(service, url, ct2), ct);
        }
    }

    /// <summary>The records of one reference entity.</summary>
    public readonly struct ReferenceEntityRecordsAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _entityCode;

        internal ReferenceEntityRecordsAccessor(AkeneoClient client, string entityCode)
        {
            _client = client;
            _entityCode = entityCode;
        }

        private string Path => $"/api/rest/v1/reference-entities/{Uri.EscapeDataString(_entityCode)}/records";

        /// <summary>A handle on one record by its code.</summary>
        public ReferenceEntityRecordHandle this[string code] => new(_client, _entityCode, code);

        /// <summary>Returns one page of records; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<ReferenceEntityRecord>> ListAsync(RecordQuery? query = null, CancellationToken ct = default)
            => FacadePlumbing.GetPageAsync<ReferenceEntityRecord>(_client.Service, Path, (query ?? new RecordQuery()).ToParameters(), PaginationStrategy.SearchAfter, ct);

        /// <summary>Streams all matching records lazily.</summary>
        public IAsyncEnumerable<ReferenceEntityRecord> StreamAsync(RecordQuery? query = null, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<ReferenceEntityRecord>(_client.Service, Path, (query ?? new RecordQuery()).ToParameters(), PaginationStrategy.SearchAfter, ct);

        /// <summary>Creates or updates one record (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<ReferenceEntityRecord> UpsertAsync(ReferenceEntityRecord record, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(record);
            ArgumentException.ThrowIfNullOrEmpty(record.Code);
            var url = $"{Path}/{Uri.EscapeDataString(record.Code)}";
            var service = _client.Service;
            return FacadePlumbing.UpsertAsync(service, url, JsonSerializer.Serialize(record),
                ct2 => FacadePlumbing.GetAsync<ReferenceEntityRecord>(service, url, ct2), ct);
        }

        /// <summary>Creates or updates many records in one HTTP call per 100 items (JSON-array batch).</summary>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<ReferenceEntityRecord> records, CancellationToken ct = default)
            => new(await BulkOperations.UpsertJsonArrayAsync(_client.Service, Path, records, ct).ConfigureAwait(false));
    }

    /// <summary>One reference-entity record by code.</summary>
    public readonly struct ReferenceEntityRecordHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _entityCode;
        private readonly string _code;

        internal ReferenceEntityRecordHandle(AkeneoClient client, string entityCode, string code)
        {
            _client = client;
            _entityCode = entityCode;
            _code = code;
        }

        private string Url => $"/api/rest/v1/reference-entities/{Uri.EscapeDataString(_entityCode)}/records/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the record; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<ReferenceEntityRecord> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ReferenceEntityRecord>(_client.Service, Url, ct);

        /// <summary>Fetches the record, or <c>null</c> when it does not exist.</summary>
        public Task<ReferenceEntityRecord?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<ReferenceEntityRecord>(_client.Service, Url, ct);
    }

    /// <summary>Records across all reference entities (search-index backed, eventually consistent).</summary>
    public sealed class AllReferenceEntityRecordsResource
    {
        private const string Path = "/api/rest/v1/reference-entities/records";

        private readonly AkeneoClient _client;

        internal AllReferenceEntityRecordsResource(AkeneoClient client) => _client = client;

        private static Dictionary<string, string> Parameters(string? referenceEntity, RecordQuery? query)
        {
            var parameters = (query ?? new RecordQuery()).ToParameters();
            if (!string.IsNullOrEmpty(referenceEntity))
                parameters["reference_entity"] = referenceEntity;
            return parameters;
        }

        /// <summary>Returns one page of records; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        /// <param name="referenceEntity">Optional reference-entity code filter.</param>
        /// <param name="query">Query options; <c>null</c> for defaults.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task<Page<ReferenceEntityRecord>> ListAsync(string? referenceEntity = null, RecordQuery? query = null, CancellationToken ct = default)
            => FacadePlumbing.GetPageAsync<ReferenceEntityRecord>(_client.Service, Path, Parameters(referenceEntity, query), PaginationStrategy.SearchAfter, ct);

        /// <summary>Streams all matching records lazily.</summary>
        /// <param name="referenceEntity">Optional reference-entity code filter.</param>
        /// <param name="query">Query options; <c>null</c> for defaults.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<ReferenceEntityRecord> StreamAsync(string? referenceEntity = null, RecordQuery? query = null, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<ReferenceEntityRecord>(_client.Service, Path, Parameters(referenceEntity, query), PaginationStrategy.SearchAfter, ct);
    }

    /// <summary>Reference-entity media files.</summary>
    public sealed class ReferenceEntityMediaFilesResource
    {
        private readonly AkeneoClient _client;

        internal ReferenceEntityMediaFilesResource(AkeneoClient client) => _client = client;

        private static string Url(string code)
            => $"/api/rest/v1/reference-entities-media-files/{FacadePlumbing.EscapeSegmentedCode(code)}";

        /// <summary>Downloads a media file fully buffered into a byte array.</summary>
        public Task<byte[]> DownloadAsync(string code, CancellationToken ct = default)
            => _client.Service.HttpGetBytesAsync(Url(code), ct);

        /// <summary>Opens a media file as an unbuffered stream. Dispose the stream to release the HTTP response.</summary>
        public Task<Stream> OpenReadAsync(string code, CancellationToken ct = default)
            => _client.Service.HttpGetStreamAsync(Url(code), ct);

        /// <summary>Uploads a media file and returns the created media-file code (no link target needed).</summary>
        public Task<string> UploadAsync(byte[] content, string fileName, string contentType, CancellationToken ct = default)
            => _client.Service.HttpPostMultipartAsync("/api/rest/v1/reference-entities-media-files", "file", content, fileName, contentType, ct: ct);

        /// <summary>Uploads a media file from a stream (buffered internally so retries stay safe) and returns the created code.</summary>
        public async Task<string> UploadAsync(Stream content, string fileName, string contentType, CancellationToken ct = default)
            => await UploadAsync(await FacadePlumbing.BufferAsync(content, ct).ConfigureAwait(false), fileName, contentType, ct).ConfigureAwait(false);
    }
}
