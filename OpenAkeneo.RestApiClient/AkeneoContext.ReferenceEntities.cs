using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    public partial class AkeneoContext
    {

        #region Reference entity

        /// <summary>Returns all reference entities as a materialised list by following keyset pagination automatically.</summary>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="ReferenceEntity"/> objects.</returns>
        public Task<List<ReferenceEntity>> GetReferenceEntityListFullAsync(CancellationToken ct = default)
            => Client.ReferenceEntities.StreamAsync(ct).ToListAsync(ct);

        /// <summary>Returns a page of reference entities, optionally starting after a cursor value.</summary>
        /// <param name="searchAfter">Cursor value for keyset pagination.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A <see cref="ReferenceEntityList"/> with HAL navigation links.</returns>
        public Task<ReferenceEntityList> GetReferenceEntityListAsync(string? searchAfter = null, CancellationToken ct = default)
        {
            var queryParameters = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(searchAfter))
                queryParameters.Add("search_after", searchAfter);
            return GetReferenceEntityListAsync(queryParameters, ct);
        }

        /// <summary>Returns a reference entity page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A <see cref="ReferenceEntityList"/> with HAL navigation links.</returns>
        public async Task<ReferenceEntityList> GetReferenceEntityListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/reference-entities";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<ReferenceEntity>(responseString, url);

            return new ReferenceEntityList { Links = links, ReferenceEntities = items };
        }

        /// <summary>Returns a single reference entity by its code.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="ReferenceEntity"/>.</returns>
        public Task<ReferenceEntity> GetReferenceEntityAsync(string referenceEntityCode, CancellationToken ct = default)
            => Client.ReferenceEntities[referenceEntityCode].GetAsync(ct);

        /// <summary>Creates or updates a reference entity via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="referenceEntity">The reference entity to create or update. <see cref="ReferenceEntity.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="ReferenceEntity"/> as returned by the API.</returns>
        public Task<ReferenceEntity> CreateOrUpdateReferenceEntityAsync(ReferenceEntity referenceEntity, CancellationToken ct = default)
            => Client.ReferenceEntities.UpsertAsync(referenceEntity, ct);

        #endregion

        #region Reference entity attribute

        /// <summary>Returns all attributes for a given reference entity.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A <see cref="ReferenceEntityAttributeList"/>.</returns>
        public Task<ReferenceEntityAttributeList> GetReferenceEntityAttributeListAsync(string referenceEntityCode, CancellationToken ct = default)
            => Client.ReferenceEntities[referenceEntityCode].Attributes.ListAsync(ct);

        /// <summary>Returns a single attribute for a reference entity.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="attributeCode">The attribute code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="ReferenceEntityAttribute"/>.</returns>
        public Task<ReferenceEntityAttribute> GetReferenceEntityAttributeAsync(string referenceEntityCode, string attributeCode, CancellationToken ct = default)
            => Client.ReferenceEntities[referenceEntityCode].Attributes[attributeCode].GetAsync(ct);

        /// <summary>Creates or updates a reference entity attribute via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="attribute">The attribute to create or update.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="ReferenceEntityAttribute"/> as returned by the API.</returns>
        public Task<ReferenceEntityAttribute> CreateOrUpdateReferenceEntityAttributeAsync(string referenceEntityCode, ReferenceEntityAttribute attribute, CancellationToken ct = default)
            => Client.ReferenceEntities[referenceEntityCode].Attributes.UpsertAsync(attribute, ct);

        #endregion

        #region Reference entity attribute option

        /// <summary>Returns all options for a given reference entity attribute.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="attributeCode">The attribute code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A <see cref="ReferenceEntityAttributeOptionList"/>.</returns>
        public Task<ReferenceEntityAttributeOptionList> GetReferenceEntityAttributeOptionListAsync(string referenceEntityCode, string attributeCode, CancellationToken ct = default)
            => Client.ReferenceEntities[referenceEntityCode].Attributes[attributeCode].Options.ListAsync(ct);

        /// <summary>Returns a single option for a reference entity attribute.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="attributeCode">The attribute code.</param>
        /// <param name="optionCode">The option code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="ReferenceEntityAttributeOption"/>.</returns>
        public Task<ReferenceEntityAttributeOption> GetReferenceEntityAttributeOptionAsync(string referenceEntityCode, string attributeCode, string optionCode, CancellationToken ct = default)
            => Client.ReferenceEntities[referenceEntityCode].Attributes[attributeCode].Options.GetAsync(optionCode, ct);

        /// <summary>Creates or updates a reference entity attribute option via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="attributeCode">The attribute code.</param>
        /// <param name="option">The option to create or update.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="ReferenceEntityAttributeOption"/> as returned by the API.</returns>
        public Task<ReferenceEntityAttributeOption> CreateOrUpdateReferenceEntityAttributeOptionAsync(string referenceEntityCode, string attributeCode, ReferenceEntityAttributeOption option, CancellationToken ct = default)
            => Client.ReferenceEntities[referenceEntityCode].Attributes[attributeCode].Options.UpsertAsync(option, ct);

        #endregion

        #region Reference entity record

        /// <summary>Streams all records for a given reference entity, following keyset pagination automatically.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="channel">Optional channel scope.</param>
        /// <param name="locales">Optional comma-separated locale codes.</param>
        /// <param name="searchAfter">Optional cursor to resume streaming from a known position.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>An async stream of <see cref="ReferenceEntityRecord"/> objects.</returns>
        public IAsyncEnumerable<ReferenceEntityRecord> StreamReferenceEntityRecordsAsync(
            string referenceEntityCode,
            string? search = null,
            string? channel = null,
            string? locales = null,
            string? searchAfter = null,
            CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<ReferenceEntityRecord>(_service,
                $"/api/rest/v1/reference-entities/{Uri.EscapeDataString(referenceEntityCode)}/records",
                RecordQueryParams(search, channel, locales, searchAfter), PaginationStrategy.SearchAfter, ct);

        /// <summary>Returns all records for a given reference entity as a materialised list by following keyset pagination automatically.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="channel">Optional channel scope.</param>
        /// <param name="locales">Optional comma-separated locale codes.</param>
        /// <param name="searchAfter">Optional cursor to start from a known position.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="ReferenceEntityRecord"/> objects.</returns>
        public Task<List<ReferenceEntityRecord>> GetReferenceEntityRecordListFullAsync(
            string referenceEntityCode,
            string? search = null,
            string? channel = null,
            string? locales = null,
            string? searchAfter = null,
            CancellationToken ct = default)
            => StreamReferenceEntityRecordsAsync(referenceEntityCode, search, channel, locales, searchAfter, ct).ToListAsync(ct);

        /// <summary>Returns a page of records for a given reference entity.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="channel">Optional channel scope.</param>
        /// <param name="locales">Optional comma-separated locale codes.</param>
        /// <param name="searchAfter">Cursor for keyset pagination.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A <see cref="ReferenceEntityRecordList"/> with HAL navigation links.</returns>
        public Task<ReferenceEntityRecordList> GetReferenceEntityRecordListAsync(string referenceEntityCode, string? search = null, string? channel = null, string? locales = null, string? searchAfter = null, CancellationToken ct = default)
            => GetReferenceEntityRecordListAsync(referenceEntityCode, RecordQueryParams(search, channel, locales, searchAfter), ct);

        /// <summary>Returns a reference entity record page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A <see cref="ReferenceEntityRecordList"/> with HAL navigation links.</returns>
        public async Task<ReferenceEntityRecordList> GetReferenceEntityRecordListAsync(string referenceEntityCode, Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/reference-entities/{Uri.EscapeDataString(referenceEntityCode)}/records";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<ReferenceEntityRecord>(responseString, url);

            return new ReferenceEntityRecordList { Links = links, ReferenceEntityRecords = items };
        }

        /// <summary>Returns a single record for a reference entity.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="recordCode">The record code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="ReferenceEntityRecord"/>.</returns>
        public Task<ReferenceEntityRecord> GetReferenceEntityRecordAsync(string referenceEntityCode, string recordCode, CancellationToken ct = default)
            => Client.ReferenceEntities[referenceEntityCode].Records[recordCode].GetAsync(ct);

        /// <summary>Creates or updates a reference entity record via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="referenceEntityCode">The reference entity code.</param>
        /// <param name="record">The record to create or update. <see cref="ReferenceEntityRecord.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="ReferenceEntityRecord"/> as returned by the API.</returns>
        public Task<ReferenceEntityRecord> CreateOrUpdateReferenceEntityRecordAsync(string referenceEntityCode, ReferenceEntityRecord record, CancellationToken ct = default)
            => Client.ReferenceEntities[referenceEntityCode].Records.UpsertAsync(record, ct);

        private static Dictionary<string, string> RecordQueryParams(string? search, string? channel, string? locales, string? searchAfter)
        {
            var query = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(search))
                query["search"] = search;
            if (!string.IsNullOrEmpty(channel))
                query["channel"] = channel;
            if (!string.IsNullOrEmpty(locales))
                query["locales"] = locales;
            if (!string.IsNullOrEmpty(searchAfter))
                query["search_after"] = searchAfter;
            return query;
        }

        #endregion

        #region Reference entity records (cross-entity)

        /// <summary>
        /// Returns a page of records across all reference entities (<c>GET /reference-entities/records</c>).
        /// Supports the <c>reference_entity</c>, <c>search</c>, <c>channel</c>, <c>locales</c> and
        /// <c>search_after</c> filters via <paramref name="queryParameters"/>.
        /// </summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A <see cref="ReferenceEntityRecordList"/> with HAL navigation links.</returns>
        public async Task<ReferenceEntityRecordList> GetAllReferenceEntityRecordListAsync(Dictionary<string, string>? queryParameters = null, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = "/api/rest/v1/reference-entities/records";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<ReferenceEntityRecord>(responseString, url);

            return new ReferenceEntityRecordList { Links = links, ReferenceEntityRecords = items };
        }

        /// <summary>Streams records across all reference entities, following keyset pagination automatically.</summary>
        /// <param name="referenceEntity">Optional reference entity code filter.</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<ReferenceEntityRecord> StreamAllReferenceEntityRecordsAsync(string? referenceEntity = null, string? search = null, CancellationToken ct = default)
        {
            var query = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(referenceEntity))
                query["reference_entity"] = referenceEntity;
            if (!string.IsNullOrEmpty(search))
                query["search"] = search;
            return FacadePlumbing.StreamAsync<ReferenceEntityRecord>(_service, "/api/rest/v1/reference-entities/records", query, PaginationStrategy.SearchAfter, ct);
        }

        #endregion

        #region Reference entity media file

        /// <summary>Downloads the binary content of a reference entity media file.</summary>
        /// <param name="mediaFileCode">The media file code as returned by the record attribute value.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Raw file bytes.</returns>
        public Task<byte[]> DownloadReferenceEntityMediaFileAsync(string mediaFileCode, CancellationToken ct = default)
            => Client.ReferenceEntities.MediaFiles.DownloadAsync(mediaFileCode, ct);

        /// <summary>Downloads a reference entity media file as an unbuffered stream (for large files). Dispose the stream to release the HTTP response.</summary>
        /// <param name="mediaFileCode">The media file code (may contain path segments separated by <c>/</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A stream over the file content.</returns>
        public Task<Stream> DownloadReferenceEntityMediaFileStreamAsync(string mediaFileCode, CancellationToken ct = default)
            => Client.ReferenceEntities.MediaFiles.OpenReadAsync(mediaFileCode, ct);

        /// <summary>Uploads a reference entity media file and returns the created file code (resolved from the 201 response headers).</summary>
        /// <param name="fileBytes">Raw file bytes.</param>
        /// <param name="fileName">Original file name (e.g. <c>portrait.jpg</c>).</param>
        /// <param name="contentType">MIME type (e.g. <c>image/jpeg</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created media-file code.</returns>
        public Task<string> UploadReferenceEntityMediaFileAsync(byte[] fileBytes, string fileName, string contentType, CancellationToken ct = default)
            => Client.ReferenceEntities.MediaFiles.UploadAsync(fileBytes, fileName, contentType, ct);

        #endregion

    }
}
