using OpenAkeneo.RestApiClient.Models;
using System.Text.Json;

namespace OpenAkeneo.RestApiClient
{
    public partial class AkeneoContext
    {

        #region Category

        /// <summary>Streams all categories, following HAL pagination automatically.</summary>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="withPosition">Include category position in tree.</param>
        /// <param name="withEnrichedAttributes">Include enriched category attribute values.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<Category> StreamCategoriesAsync(string? search = null, bool withCount = false, bool withPosition = false, bool withEnrichedAttributes = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<Category>(_service, "/api/rest/v1/categories",
                CategoryQueryParams(search, withCount, withPosition, withEnrichedAttributes), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all categories as a materialised list.</summary>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="withPosition">Include category position in tree.</param>
        /// <param name="withEnrichedAttributes">Include enriched category attribute values.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="Category"/> objects.</returns>
        public Task<List<Category>> GetCategoryListFullAsync(string? search = null, bool withCount = false, bool withPosition = false, bool withEnrichedAttributes = false, CancellationToken ct = default)
            => StreamCategoriesAsync(search, withCount, withPosition, withEnrichedAttributes, ct).ToListAsync(ct);

        /// <summary>Returns a single page of categories.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="withPosition">Include category position in tree.</param>
        /// <param name="withEnrichedAttributes">Include enriched category attribute values.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="CategoryList"/> with HAL navigation links.</returns>
        public Task<CategoryList> GetCategoryListAsync(int page = 1, int limit = 100, string? search = null, bool withCount = false, bool withPosition = false, bool withEnrichedAttributes = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetCategoryListAsync(CategoryQueryParams(search, withCount, withPosition, withEnrichedAttributes, page, limit), ct);
        }

        /// <summary>Returns a category page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="CategoryList"/> with HAL navigation links.</returns>
        public async Task<CategoryList> GetCategoryListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/categories";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<Category>(responseString, url);

            return new CategoryList { Links = links, Categories = items };
        }

        /// <summary>Returns a single category by its code.</summary>
        /// <param name="code">The category code.</param>
        /// <param name="withPosition">Include category position in tree.</param>
        /// <param name="withEnrichedAttributes">Include enriched category attribute values.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="Category"/>.</returns>
        public Task<Category> GetCategoryAsync(string code, bool withPosition = false, bool withEnrichedAttributes = false, CancellationToken ct = default)
            => Client.Categories[code].GetAsync(withPosition, withEnrichedAttributes, ct);

        /// <summary>Returns a single category by its code using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="code">The category code.</param>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="Category"/>.</returns>
        public Task<Category> GetCategoryAsync(string code, Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/categories/{Uri.EscapeDataString(code)}";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);
            return FacadePlumbing.GetAsync<Category>(_service, url, ct);
        }

        /// <summary>Downloads the binary content of a category media file.</summary>
        /// <param name="filePath">The media file path as returned by the category attribute value.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Raw file bytes.</returns>
        public Task<byte[]> DownloadCategoryMediaFileAsync(string filePath, CancellationToken ct = default)
            => Client.Categories.MediaFiles.DownloadAsync(filePath, ct);

        /// <summary>Downloads a category media file as an unbuffered stream (for large files). Dispose the stream to release the HTTP response.</summary>
        /// <param name="filePath">The media file path as returned by the category attribute value.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A stream over the file content.</returns>
        public Task<Stream> DownloadCategoryMediaFileStreamAsync(string filePath, CancellationToken ct = default)
            => Client.Categories.MediaFiles.OpenReadAsync(filePath, ct);

        /// <summary>Creates or updates a category via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="category">The category to create or update. <see cref="Category.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="Category"/> as returned by the API.</returns>
        public Task<Category> CreateOrUpdateCategoryAsync(Category category, CancellationToken ct = default)
            // Not delegated to the facade: the historical re-fetch carries the explicit
            // with_position/with_enriched_attributes=false query, which must stay byte-identical.
            => PatchAndFetchAsync($"/api/rest/v1/categories/{Uri.EscapeDataString(category.Code)}",
                JsonSerializer.Serialize(category), () => GetCategoryAsync(category.Code, ct: ct), ct);

        /// <summary>Creates a new category via HTTP POST and returns the created entity.</summary>
        /// <param name="category">The category to create.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created <see cref="Category"/>.</returns>
        public async Task<Category> CreateCategoryAsync(Category category, CancellationToken ct = default)
        {
            // POST returns 201 with an empty body per the Akeneo spec, so fetch the created entity
            // (with the historical explicit query on the re-fetch — see CreateOrUpdateCategoryAsync).
            await _service.HttpPostAsync("/api/rest/v1/categories", JsonSerializer.Serialize(category), ct).ConfigureAwait(false);
            return await GetCategoryAsync(category.Code, ct: ct).ConfigureAwait(false);
        }

        /// <summary>
        /// Uploads a category media file and returns the created file code (resolved from the 201
        /// response headers). The API requires the <paramref name="categoryJson"/> part describing
        /// which enriched-category attribute value the file belongs to.
        /// </summary>
        /// <param name="fileBytes">Raw file bytes.</param>
        /// <param name="fileName">Original file name (e.g. <c>banner.jpg</c>).</param>
        /// <param name="contentType">MIME type (e.g. <c>image/jpeg</c>).</param>
        /// <param name="categoryJson">
        /// JSON object with the target category reference (required by the API), e.g.
        /// <c>{"code":"ecomm","attribute_code":"image_1","channel":"ecommerce","locale":"en_US"}</c>.
        /// </param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created media-file code.</returns>
        public Task<string> UploadCategoryMediaFileAsync(byte[] fileBytes, string fileName, string contentType, string categoryJson, CancellationToken ct = default)
        {
            // POST /category-media-files requires a "category" part alongside "file" per the Akeneo spec.
            ArgumentException.ThrowIfNullOrEmpty(categoryJson);
            var extraParts = new Dictionary<string, string> { ["category"] = categoryJson };
            return _service.HttpPostMultipartAsync("/api/rest/v1/category-media-files", "file", fileBytes, fileName, contentType, extraParts, ct);
        }

        private static Dictionary<string, string> CategoryQueryParams(string? search, bool withCount, bool withPosition, bool withEnrichedAttributes, int page = 1, int limit = 100)
        {
            var query = SearchPageQuery(search, withCount, page, limit);
            query["with_position"] = withPosition ? "true" : "false";
            query["with_enriched_attributes"] = withEnrichedAttributes ? "true" : "false";
            return query;
        }

        #endregion

    }
}
