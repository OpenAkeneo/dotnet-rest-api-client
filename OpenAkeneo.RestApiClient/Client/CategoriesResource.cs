using System.Net;
using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>Categories and their (enriched-category) media files.</summary>
    public sealed class CategoriesResource
    {
        private const string Path = "/api/rest/v1/categories";

        private readonly AkeneoClient _client;

        internal CategoriesResource(AkeneoClient client)
        {
            _client = client;
            MediaFiles = new CategoryMediaFilesResource(client);
        }

        /// <summary>Enriched-category media files (download; upload with <see cref="MediaTarget.Category"/>).</summary>
        public CategoryMediaFilesResource MediaFiles { get; }

        /// <summary>A handle on one category by its code.</summary>
        public CategoryHandle this[string code]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(code);
                return new CategoryHandle(_client, code);
            }
        }

        /// <summary>Returns one page of categories; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<Category>> ListAsync(CategoryQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new CategoryQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<Category>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all matching categories lazily across all pages.</summary>
        public IAsyncEnumerable<Category> StreamAsync(CategoryQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new CategoryQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<Category>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Creates or updates one category (PATCH-merge), then returns the refreshed entity.</summary>
        public Task<Category> UpsertAsync(Category category, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(category);
            ArgumentException.ThrowIfNullOrEmpty(category.Code);
            var url = $"{Path}/{Uri.EscapeDataString(category.Code)}";
            // Re-fetch through the handle's GetAsync defaults (with_position=false&with_enriched_attributes=false)
            // to match the flat surface's historical, byte-identical re-fetch query — see AkeneoContext.Categories.cs.
            return FacadePlumbing.UpsertAsync(_client.Service, url, JsonSerializer.Serialize(category),
                ct2 => this[category.Code].GetAsync(ct: ct2), ct);
        }

        /// <summary>Creates or updates many categories in one HTTP call per 100 items.</summary>
        public async Task<BulkResult> UpsertManyAsync(IEnumerable<Category> categories, CancellationToken ct = default)
            => new(await BulkOperations.UpsertNdjsonAsync(_client.Service, Path, categories, ct).ConfigureAwait(false));

        /// <summary>Creates a new category via POST (fails with 422 if it already exists).</summary>
        public async Task<Category> CreateAsync(Category category, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(category);
            ArgumentException.ThrowIfNullOrEmpty(category.Code);
            await _client.Service.HttpPostAsync(Path, JsonSerializer.Serialize(category), ct).ConfigureAwait(false);
            // Same historical re-fetch query as UpsertAsync — see the comment there.
            return await this[category.Code].GetAsync(ct: ct).ConfigureAwait(false);
        }
    }

    /// <summary>One category by code.</summary>
    public readonly struct CategoryHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _code;

        internal CategoryHandle(AkeneoClient client, string code)
        {
            _client = client;
            _code = code;
        }

        private string Url => $"/api/rest/v1/categories/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the category, optionally with tree position and enriched attribute values.</summary>
        public Task<Category> GetAsync(bool withPosition = false, bool withEnrichedAttributes = false, CancellationToken ct = default)
        {
            var url = Url + AkeneoContextHelpers.BuildQueryString(new Dictionary<string, string>
            {
                ["with_position"] = withPosition ? "true" : "false",
                ["with_enriched_attributes"] = withEnrichedAttributes ? "true" : "false"
            });
            return FacadePlumbing.GetAsync<Category>(_client.Service, url, ct);
        }

        /// <summary>Fetches the category, optionally with tree position and enriched attribute values, or <c>null</c> when it does not exist.</summary>
        public async Task<Category?> GetOrDefaultAsync(bool withPosition = false, bool withEnrichedAttributes = false, CancellationToken ct = default)
        {
            try
            {
                return await GetAsync(withPosition, withEnrichedAttributes, ct).ConfigureAwait(false);
            }
            catch (AkeneoApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }
    }

    /// <summary>Enriched-category media files.</summary>
    public sealed class CategoryMediaFilesResource
    {
        private readonly AkeneoClient _client;

        internal CategoryMediaFilesResource(AkeneoClient client) => _client = client;

        private static string DownloadUrl(string filePath)
            => $"/api/rest/v1/category-media-files/{FacadePlumbing.EscapeSegmentedCode(filePath)}/download";

        /// <summary>Downloads a category media file fully buffered into a byte array.</summary>
        /// <param name="filePath">The media file path as returned by the category attribute value.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task<byte[]> DownloadAsync(string filePath, CancellationToken ct = default)
            => _client.Service.HttpGetBytesAsync(DownloadUrl(filePath), ct);

        /// <summary>Opens a category media file as an unbuffered stream. Dispose the stream to release the HTTP response.</summary>
        /// <param name="filePath">The media file path as returned by the category attribute value.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task<Stream> OpenReadAsync(string filePath, CancellationToken ct = default)
            => _client.Service.HttpGetStreamAsync(DownloadUrl(filePath), ct);

        /// <summary>
        /// Uploads a category media file and links it to the attribute value described by
        /// <paramref name="target"/> (<see cref="MediaTarget.Category"/> — required by the API;
        /// needs the enriched-categories feature).
        /// </summary>
        /// <returns>The created media-file code.</returns>
        public Task<string> UploadAsync(byte[] content, string fileName, string contentType, MediaTarget target, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(target);
            target.EnsureKind("category media", "category");
            return _client.Service.HttpPostMultipartAsync("/api/rest/v1/category-media-files", "file", content, fileName, contentType, target.ToExtraParts(), ct);
        }

        /// <summary>Uploads a category media file from a stream (buffered internally so retries stay safe) and links it to <paramref name="target"/>.</summary>
        /// <returns>The created media-file code.</returns>
        public async Task<string> UploadAsync(Stream content, string fileName, string contentType, MediaTarget target, CancellationToken ct = default)
            => await UploadAsync(await FacadePlumbing.BufferAsync(content, ct).ConfigureAwait(false), fileName, contentType, target, ct).ConfigureAwait(false);
    }
}
