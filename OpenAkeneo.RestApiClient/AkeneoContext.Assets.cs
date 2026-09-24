using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    public partial class AkeneoContext
    {

        #region Asset family

        /// <summary>Returns all asset families as a materialised list by following keyset pagination automatically.</summary>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="AssetFamily"/> objects.</returns>
        public Task<List<AssetFamily>> GetAssetFamilyListFullAsync(CancellationToken ct = default)
            => Client.AssetFamilies.StreamAsync(ct).ToListAsync(ct);

        /// <summary>Streams all asset families, following keyset pagination automatically.</summary>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<AssetFamily> StreamAssetFamiliesAsync(CancellationToken ct = default)
            => Client.AssetFamilies.StreamAsync(ct);

        /// <summary>Returns a page of asset families, optionally starting after a cursor value.</summary>
        /// <param name="searchAfter">Cursor value for keyset pagination (use the last code from the previous page).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>An <see cref="AssetFamilyList"/> with HAL navigation links.</returns>
        public Task<AssetFamilyList> GetAssetFamilyListAsync(string? searchAfter = null, CancellationToken ct = default)
        {
            var queryParameters = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(searchAfter))
                queryParameters.Add("search_after", searchAfter);
            return GetAssetFamilyListAsync(queryParameters, ct);
        }

        /// <summary>Returns an asset family page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>An <see cref="AssetFamilyList"/> with HAL navigation links.</returns>
        public async Task<AssetFamilyList> GetAssetFamilyListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/asset-families";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<AssetFamily>(responseString, url);

            return new AssetFamilyList { Links = links, AssetFamilies = items };
        }

        /// <summary>Returns a single asset family by its code.</summary>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="AssetFamily"/>.</returns>
        public Task<AssetFamily> GetAssetFamilyAsync(string assetFamilyCode, CancellationToken ct = default)
            => Client.AssetFamilies[assetFamilyCode].GetAsync(ct);

        /// <summary>Creates or updates an asset family via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="assetFamily">The asset family to create or update. <see cref="AssetFamily.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="AssetFamily"/> as returned by the API.</returns>
        public Task<AssetFamily> CreateOrUpdateAssetFamilyAsync(AssetFamily assetFamily, CancellationToken ct = default)
            => Client.AssetFamilies.UpsertAsync(assetFamily, ct);

        #endregion

        #region Asset attribute

        /// <summary>Returns all attributes for a given asset family.</summary>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>An <see cref="AssetAttributeList"/>.</returns>
        public Task<AssetAttributeList> GetAssetAttributeListAsync(string assetFamilyCode, CancellationToken ct = default)
            => Client.AssetFamilies[assetFamilyCode].Attributes.ListAsync(ct);

        /// <summary>Returns a single attribute for an asset family.</summary>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="assetAttributeCode">The attribute code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="AssetAttribute"/>.</returns>
        public Task<AssetAttribute> GetAssetAttributeAsync(string assetFamilyCode, string assetAttributeCode, CancellationToken ct = default)
            => Client.AssetFamilies[assetFamilyCode].Attributes[assetAttributeCode].GetAsync(ct);

        /// <summary>Creates or updates an asset attribute via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="assetAttribute">The attribute to create or update.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="AssetAttribute"/> as returned by the API.</returns>
        public Task<AssetAttribute> CreateOrUpdateAssetAttributeAsync(string assetFamilyCode, AssetAttribute assetAttribute, CancellationToken ct = default)
            => Client.AssetFamilies[assetFamilyCode].Attributes.UpsertAsync(assetAttribute, ct);

        #endregion

        #region Asset attribute option

        /// <summary>Returns all options for a given asset attribute.</summary>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="assetAttributeCode">The attribute code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>An <see cref="AssetAttributeOptionList"/>.</returns>
        public Task<AssetAttributeOptionList> GetAssetAttributeOptionListAsync(string assetFamilyCode, string assetAttributeCode, CancellationToken ct = default)
            => Client.AssetFamilies[assetFamilyCode].Attributes[assetAttributeCode].Options.ListAsync(ct);

        /// <summary>Returns a single option for an asset attribute.</summary>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="assetAttributeCode">The attribute code.</param>
        /// <param name="optionCode">The option code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="AssetAttributeOption"/>.</returns>
        public Task<AssetAttributeOption> GetAssetAttributeOptionAsync(string assetFamilyCode, string assetAttributeCode, string optionCode, CancellationToken ct = default)
            => Client.AssetFamilies[assetFamilyCode].Attributes[assetAttributeCode].Options.GetAsync(optionCode, ct);

        /// <summary>Creates or updates an asset attribute option via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="assetAttributeCode">The attribute code.</param>
        /// <param name="option">The option to create or update.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="AssetAttributeOption"/> as returned by the API.</returns>
        public Task<AssetAttributeOption> CreateOrUpdateAssetAttributeOptionAsync(string assetFamilyCode, string assetAttributeCode, AssetAttributeOption option, CancellationToken ct = default)
            => Client.AssetFamilies[assetFamilyCode].Attributes[assetAttributeCode].Options.UpsertAsync(option, ct);

        #endregion

        #region Asset media file

        /// <summary>Downloads the binary content of an asset media file.</summary>
        /// <param name="mediaFileCode">The media file code (as returned by the asset value data; may contain path segments separated by <c>/</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Raw file bytes.</returns>
        public Task<byte[]> DownloadAssetMediaFileAsync(string mediaFileCode, CancellationToken ct = default)
            => Client.AssetFamilies.MediaFiles.DownloadAsync(mediaFileCode, ct);

        /// <summary>Downloads an asset media file as an unbuffered stream (for large files). Dispose the stream to release the HTTP response.</summary>
        /// <param name="mediaFileCode">The media file code (may contain path segments separated by <c>/</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A stream over the file content.</returns>
        public Task<Stream> DownloadAssetMediaFileStreamAsync(string mediaFileCode, CancellationToken ct = default)
            => Client.AssetFamilies.MediaFiles.OpenReadAsync(mediaFileCode, ct);

        /// <summary>Uploads an asset media file and returns the created file code (resolved from the 201 response headers).</summary>
        /// <param name="fileBytes">Raw file bytes.</param>
        /// <param name="fileName">Original file name (e.g. <c>image.jpg</c>).</param>
        /// <param name="contentType">MIME type (e.g. <c>image/jpeg</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created media-file code.</returns>
        public Task<string> UploadAssetMediaFileAsync(byte[] fileBytes, string fileName, string contentType, CancellationToken ct = default)
            => Client.AssetFamilies.MediaFiles.UploadAsync(fileBytes, fileName, contentType, ct);

        #endregion

        #region Asset

        /// <summary>Streams all assets in a given family, following HAL pagination automatically.</summary>
        /// <param name="assetFamilyCode">The asset family code to list assets from.</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="searchAfter">Cursor for keyset pagination.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<Asset> StreamAssetsAsync(string assetFamilyCode, string? search = null, string? searchAfter = null, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<Asset>(_service,
                $"/api/rest/v1/asset-families/{Uri.EscapeDataString(assetFamilyCode)}/assets",
                AssetQueryParams(search, searchAfter), PaginationStrategy.SearchAfter, ct);

        /// <summary>Returns all assets in a given family as a materialised list.</summary>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="searchAfter">Cursor for keyset pagination.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="Asset"/> objects in the family.</returns>
        public Task<List<Asset>> GetAssetListFullAsync(string assetFamilyCode, string? search = null, string? searchAfter = null, CancellationToken ct = default)
            => StreamAssetsAsync(assetFamilyCode, search, searchAfter, ct).ToListAsync(ct);

        /// <summary>Returns a single page of assets for a given family.</summary>
        /// <remarks>The Akeneo assets endpoint paginates only via <c>search_after</c>; there is no page-number pagination.</remarks>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="searchAfter">Cursor for keyset pagination (use the value from the previous page's <c>next</c> link).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="AssetList"/> with HAL navigation links.</returns>
        public Task<AssetList> GetAssetListAsync(string assetFamilyCode, int limit = 100, string? search = null, string? searchAfter = null, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateLimit(limit);
            return GetAssetListAsync(assetFamilyCode, AssetQueryParams(search, searchAfter, limit), ct);
        }

        /// <summary>Returns an asset page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="AssetList"/> with HAL navigation links.</returns>
        public async Task<AssetList> GetAssetListAsync(string assetFamilyCode, Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/asset-families/{Uri.EscapeDataString(assetFamilyCode)}/assets";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<Asset>(responseString, url);

            return new AssetList { Links = links, Assets = items };
        }

        /// <summary>Returns a single asset by its code within a given family.</summary>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="code">The asset code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="Asset"/>.</returns>
        public Task<Asset> GetAssetAsync(string assetFamilyCode, string code, CancellationToken ct = default)
            => Client.AssetFamilies[assetFamilyCode].Assets[code].GetAsync(ct);

        /// <summary>Creates or updates an asset via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="asset">The asset to create or update. <see cref="Asset.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="Asset"/> as returned by the API.</returns>
        public Task<Asset> CreateOrUpdateAssetAsync(string assetFamilyCode, Asset asset, CancellationToken ct = default)
            => Client.AssetFamilies[assetFamilyCode].Assets.UpsertAsync(asset, ct);

        /// <summary>Deletes an asset by its code within a given family.</summary>
        /// <param name="assetFamilyCode">The asset family code.</param>
        /// <param name="code">The asset code to delete.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task DeleteAssetAsync(string assetFamilyCode, string code, CancellationToken ct = default)
            => Client.AssetFamilies[assetFamilyCode].Assets[code].DeleteAsync(ct);

        private static Dictionary<string, string> AssetQueryParams(string? search, string? searchAfter, int limit = 100)
        {
            var query = new Dictionary<string, string> { ["limit"] = limit.ToString() };
            if (!string.IsNullOrEmpty(search))
                query["search"] = search;
            if (!string.IsNullOrEmpty(searchAfter))
                query["search_after"] = searchAfter;
            return query;
        }

        #endregion

    }
}
