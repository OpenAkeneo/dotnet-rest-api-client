using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// Asset families, their attributes/options, assets, and asset media files. Listings
    /// paginate via <c>search_after</c> cursors. Assets are deletable; families and attributes
    /// are not.
    /// </summary>
    public sealed class AssetFamiliesResource
    {
        private const string Path = "/api/rest/v1/asset-families";

        private readonly AkeneoClient _client;

        internal AssetFamiliesResource(AkeneoClient client)
        {
            _client = client;
            MediaFiles = new AssetMediaFilesResource(client);
        }

        /// <summary>Asset media files (upload needs no link target; attach the returned code to an asset value).</summary>
        public AssetMediaFilesResource MediaFiles { get; }

        /// <summary>A handle on one asset family by its code.</summary>
        public AssetFamilyHandle this[string code]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(code);
                return new AssetFamilyHandle(_client, code);
            }
        }

        /// <summary>Returns one page of asset families; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<AssetFamily>> ListAsync(CancellationToken ct = default)
            => FacadePlumbing.GetPageAsync<AssetFamily>(_client.Service, Path, new Dictionary<string, string>(), PaginationStrategy.SearchAfter, ct);

        /// <summary>Streams all asset families lazily.</summary>
        public IAsyncEnumerable<AssetFamily> StreamAsync(CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<AssetFamily>(_client.Service, Path, new Dictionary<string, string>(), PaginationStrategy.SearchAfter, ct);

        /// <summary>Creates or updates one asset family (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<AssetFamily> UpsertAsync(AssetFamily family, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(family);
            ArgumentException.ThrowIfNullOrEmpty(family.Code);
            var url = $"{Path}/{Uri.EscapeDataString(family.Code)}";
            return FacadePlumbing.UpsertAsync(_client.Service, url, JsonSerializer.Serialize(family),
                ct2 => FacadePlumbing.GetAsync<AssetFamily>(_client.Service, url, ct2), ct);
        }
    }

    /// <summary>One asset family by code, with attributes and assets.</summary>
    public readonly struct AssetFamilyHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _code;

        internal AssetFamilyHandle(AkeneoClient client, string code)
        {
            _client = client;
            _code = code;
        }

        private string Url => $"/api/rest/v1/asset-families/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the asset family; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<AssetFamily> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<AssetFamily>(_client.Service, Url, ct);

        /// <summary>Fetches the asset family, or <c>null</c> when it does not exist.</summary>
        public Task<AssetFamily?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<AssetFamily>(_client.Service, Url, ct);

        /// <summary>The attributes of this asset family.</summary>
        public AssetAttributesAccessor Attributes => new(_client, _code);

        /// <summary>The assets of this asset family.</summary>
        public AssetsAccessor Assets => new(_client, _code);
    }

    /// <summary>The attributes of one asset family.</summary>
    public readonly struct AssetAttributesAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _familyCode;

        internal AssetAttributesAccessor(AkeneoClient client, string familyCode)
        {
            _client = client;
            _familyCode = familyCode;
        }

        private string Path => $"/api/rest/v1/asset-families/{Uri.EscapeDataString(_familyCode)}/attributes";

        /// <summary>A handle on one asset attribute by its code.</summary>
        public AssetAttributeHandle this[string code] => new(_client, _familyCode, code);

        /// <summary>Returns all attributes (the endpoint is not paginated).</summary>
        public Task<AssetAttributeList> ListAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<AssetAttributeList>(_client.Service, Path, ct);

        /// <summary>Creates or updates one attribute (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<AssetAttribute> UpsertAsync(AssetAttribute attribute, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(attribute);
            ArgumentException.ThrowIfNullOrEmpty(attribute.Code);
            var url = $"{Path}/{Uri.EscapeDataString(attribute.Code)}";
            var service = _client.Service;
            return FacadePlumbing.UpsertAsync(service, url, JsonSerializer.Serialize(attribute),
                ct2 => FacadePlumbing.GetAsync<AssetAttribute>(service, url, ct2), ct);
        }
    }

    /// <summary>One asset attribute, with its options.</summary>
    public readonly struct AssetAttributeHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _familyCode;
        private readonly string _code;

        internal AssetAttributeHandle(AkeneoClient client, string familyCode, string code)
        {
            _client = client;
            _familyCode = familyCode;
            _code = code;
        }

        private string Url => $"/api/rest/v1/asset-families/{Uri.EscapeDataString(_familyCode)}/attributes/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the attribute; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<AssetAttribute> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<AssetAttribute>(_client.Service, Url, ct);

        /// <summary>Fetches the attribute, or <c>null</c> when it does not exist.</summary>
        public Task<AssetAttribute?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<AssetAttribute>(_client.Service, Url, ct);

        /// <summary>The options of this (single/multiple-option) attribute.</summary>
        public AssetAttributeOptionsAccessor Options => new(_client, _familyCode, _code);
    }

    /// <summary>The options of one asset attribute.</summary>
    public readonly struct AssetAttributeOptionsAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _familyCode;
        private readonly string _attributeCode;

        internal AssetAttributeOptionsAccessor(AkeneoClient client, string familyCode, string attributeCode)
        {
            _client = client;
            _familyCode = familyCode;
            _attributeCode = attributeCode;
        }

        private string Path => $"/api/rest/v1/asset-families/{Uri.EscapeDataString(_familyCode)}/attributes/{Uri.EscapeDataString(_attributeCode)}/options";

        /// <summary>Returns all options (the endpoint is not paginated).</summary>
        public Task<AssetAttributeOptionList> ListAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<AssetAttributeOptionList>(_client.Service, Path, ct);

        /// <summary>Fetches one option by code; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<AssetAttributeOption> GetAsync(string code, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(code);
            return FacadePlumbing.GetAsync<AssetAttributeOption>(_client.Service, $"{Path}/{Uri.EscapeDataString(code)}", ct);
        }

        /// <summary>Creates or updates one option (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<AssetAttributeOption> UpsertAsync(AssetAttributeOption option, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(option);
            ArgumentException.ThrowIfNullOrEmpty(option.Code);
            var url = $"{Path}/{Uri.EscapeDataString(option.Code)}";
            var service = _client.Service;
            return FacadePlumbing.UpsertAsync(service, url, JsonSerializer.Serialize(option),
                ct2 => FacadePlumbing.GetAsync<AssetAttributeOption>(service, url, ct2), ct);
        }
    }

    /// <summary>The assets of one asset family.</summary>
    public readonly struct AssetsAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _familyCode;

        internal AssetsAccessor(AkeneoClient client, string familyCode)
        {
            _client = client;
            _familyCode = familyCode;
        }

        private string Path => $"/api/rest/v1/asset-families/{Uri.EscapeDataString(_familyCode)}/assets";

        /// <summary>A handle on one asset by its code.</summary>
        public AssetHandle this[string code] => new(_client, _familyCode, code);

        /// <summary>Returns one page of assets; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<Asset>> ListAsync(AssetQuery? query = null, CancellationToken ct = default)
            => FacadePlumbing.GetPageAsync<Asset>(_client.Service, Path, (query ?? new AssetQuery()).ToParameters(), PaginationStrategy.SearchAfter, ct);

        /// <summary>Streams all matching assets lazily.</summary>
        public IAsyncEnumerable<Asset> StreamAsync(AssetQuery? query = null, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<Asset>(_client.Service, Path, (query ?? new AssetQuery()).ToParameters(), PaginationStrategy.SearchAfter, ct);

        /// <summary>Creates or updates one asset (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<Asset> UpsertAsync(Asset asset, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(asset);
            ArgumentException.ThrowIfNullOrEmpty(asset.Code);
            var url = $"{Path}/{Uri.EscapeDataString(asset.Code)}";
            var service = _client.Service;
            return FacadePlumbing.UpsertAsync(service, url, JsonSerializer.Serialize(asset),
                ct2 => FacadePlumbing.GetAsync<Asset>(service, url, ct2), ct);
        }

        /// <summary>Creates or updates many assets in one HTTP call per 100 items (JSON-array batch).</summary>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<Asset> assets, CancellationToken ct = default)
            => new(await BulkOperations.UpsertJsonArrayAsync(_client.Service, Path, assets, ct).ConfigureAwait(false));
    }

    /// <summary>One asset by code.</summary>
    public readonly struct AssetHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _familyCode;
        private readonly string _code;

        internal AssetHandle(AkeneoClient client, string familyCode, string code)
        {
            _client = client;
            _familyCode = familyCode;
            _code = code;
        }

        private string Url => $"/api/rest/v1/asset-families/{Uri.EscapeDataString(_familyCode)}/assets/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the asset; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<Asset> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<Asset>(_client.Service, Url, ct);

        /// <summary>Fetches the asset, or <c>null</c> when it does not exist.</summary>
        public Task<Asset?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<Asset>(_client.Service, Url, ct);

        /// <summary>Deletes the asset.</summary>
        public Task DeleteAsync(CancellationToken ct = default)
            => FacadePlumbing.DeleteAsync(_client.Service, Url, ct);
    }

    /// <summary>Asset media files (cross-family).</summary>
    public sealed class AssetMediaFilesResource
    {
        private readonly AkeneoClient _client;

        internal AssetMediaFilesResource(AkeneoClient client) => _client = client;

        private static string Url(string code)
            => $"/api/rest/v1/asset-media-files/{FacadePlumbing.EscapeSegmentedCode(code)}";

        /// <summary>Downloads a media file fully buffered into a byte array.</summary>
        public Task<byte[]> DownloadAsync(string code, CancellationToken ct = default)
            => _client.Service.HttpGetBytesAsync(Url(code), ct);

        /// <summary>Opens a media file as an unbuffered stream. Dispose the stream to release the HTTP response.</summary>
        public Task<Stream> OpenReadAsync(string code, CancellationToken ct = default)
            => _client.Service.HttpGetStreamAsync(Url(code), ct);

        /// <summary>Uploads a media file and returns the created media-file code (no link target needed; attach the code to an asset value afterwards).</summary>
        public Task<string> UploadAsync(byte[] content, string fileName, string contentType, CancellationToken ct = default)
            => _client.Service.HttpPostMultipartAsync("/api/rest/v1/asset-media-files", "file", content, fileName, contentType, ct: ct);

        /// <summary>Uploads a media file from a stream (buffered internally so retries stay safe) and returns the created code.</summary>
        public async Task<string> UploadAsync(Stream content, string fileName, string contentType, CancellationToken ct = default)
            => await UploadAsync(await FacadePlumbing.BufferAsync(content, ct).ConfigureAwait(false), fileName, contentType, ct).ConfigureAwait(false);
    }
}
