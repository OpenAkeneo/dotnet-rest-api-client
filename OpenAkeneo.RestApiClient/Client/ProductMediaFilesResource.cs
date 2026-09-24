using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// Product media files (<c>/media-files</c>): metadata, listing, downloads (streaming or
    /// buffered), and uploads. Uploads require a typed <see cref="MediaTarget"/> — the API
    /// links the file to a product or product-model attribute value in the same call.
    /// </summary>
    public sealed class ProductMediaFilesResource
    {
        private const string Path = "/api/rest/v1/media-files";

        private readonly AkeneoClient _client;

        internal ProductMediaFilesResource(AkeneoClient client) => _client = client;

        /// <summary>
        /// Uploads a media file and links it to the attribute value described by
        /// <paramref name="target"/> (<see cref="MediaTarget.Product"/> or
        /// <see cref="MediaTarget.ProductModel"/> — required by the API).
        /// </summary>
        /// <returns>The created media-file code.</returns>
        public Task<string> UploadAsync(byte[] content, string fileName, string contentType, MediaTarget target, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(target);
            target.EnsureKind("product media", "product", "product_model");
            return _client.Service.HttpPostMultipartAsync(Path, "file", content, fileName, contentType, target.ToExtraParts(), ct);
        }

        /// <summary>Uploads a media file from a stream (buffered internally so retries stay safe) and links it to <paramref name="target"/>.</summary>
        /// <returns>The created media-file code.</returns>
        public async Task<string> UploadAsync(Stream content, string fileName, string contentType, MediaTarget target, CancellationToken ct = default)
            => await UploadAsync(await FacadePlumbing.BufferAsync(content, ct).ConfigureAwait(false), fileName, contentType, target, ct).ConfigureAwait(false);

        /// <summary>A handle on one media file by its code (codes contain <c>/</c> segments — pass them whole).</summary>
        public ProductMediaFileHandle this[string code]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(code);
                return new ProductMediaFileHandle(_client, code);
            }
        }

        /// <summary>Returns one page of media files; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        /// <param name="query">Query options; <c>null</c> for defaults.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task<Page<ProductMediaFile>> ListAsync(MediaFileQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new MediaFileQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<ProductMediaFile>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all media files lazily across all pages.</summary>
        /// <param name="query">Query options; <c>null</c> for defaults.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<ProductMediaFile> StreamAsync(MediaFileQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new MediaFileQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<ProductMediaFile>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }
    }

    /// <summary>One product media file: metadata and content download.</summary>
    public readonly struct ProductMediaFileHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _code;

        internal ProductMediaFileHandle(AkeneoClient client, string code)
        {
            _client = client;
            _code = code;
        }

        private string Url => $"/api/rest/v1/media-files/{FacadePlumbing.EscapeSegmentedCode(_code)}";

        /// <summary>Fetches the media file metadata; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<ProductMediaFile> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ProductMediaFile>(_client.Service, Url, ct);

        /// <summary>Fetches the media file metadata, or <c>null</c> when it does not exist.</summary>
        public Task<ProductMediaFile?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<ProductMediaFile>(_client.Service, Url, ct);

        /// <summary>Downloads the file content fully buffered into a byte array.</summary>
        public Task<byte[]> DownloadAsync(CancellationToken ct = default)
            => _client.Service.HttpGetBytesAsync(Url + "/download", ct);

        /// <summary>Opens the file content as an unbuffered stream (for large files). Dispose the stream to release the HTTP response.</summary>
        public Task<Stream> OpenReadAsync(CancellationToken ct = default)
            => _client.Service.HttpGetStreamAsync(Url + "/download", ct);
    }
}
