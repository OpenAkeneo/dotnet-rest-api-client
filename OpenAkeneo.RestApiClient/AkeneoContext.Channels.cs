using OpenAkeneo.RestApiClient.Models;
using System.Text.Json;

namespace OpenAkeneo.RestApiClient
{
    public partial class AkeneoContext
    {

        #region Channel

        /// <summary>Streams all channels, following HAL pagination automatically.</summary>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<Channel> StreamChannelsAsync(bool withCount = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<Channel>(_service, "/api/rest/v1/channels", PageQuery(withCount), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all channels as a materialised list.</summary>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="Channel"/> objects.</returns>
        public Task<List<Channel>> GetChannelListFullAsync(bool withCount = false, CancellationToken ct = default)
            => StreamChannelsAsync(withCount, ct).ToListAsync(ct);

        /// <summary>Returns a single page of channels.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="ChannelList"/> with HAL navigation links.</returns>
        public Task<ChannelList> GetChannelListAsync(int page = 1, int limit = 100, bool withCount = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetChannelListAsync(PageQuery(withCount, page, limit), ct);
        }

        /// <summary>Returns a channel page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="ChannelList"/> with HAL navigation links.</returns>
        public async Task<ChannelList> GetChannelListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/channels";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<Channel>(responseString, url);

            return new ChannelList { Links = links, Channels = items };
        }

        /// <summary>Returns a single channel by its code.</summary>
        /// <param name="channelCode">The channel code.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="Channel"/>.</returns>
        public Task<Channel> GetChannelAsync(string channelCode, CancellationToken ct = default)
            => Client.Channels[channelCode].GetAsync(ct);

        /// <summary>Creates or updates a channel via HTTP PATCH then returns the refreshed entity.</summary>
        /// <param name="channel">The channel to create or update. <see cref="Channel.Code"/> must be set.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The updated <see cref="Channel"/> as returned by the API.</returns>
        public Task<Channel> CreateOrUpdateChannelAsync(Channel channel, CancellationToken ct = default)
            => Client.Channels.UpsertAsync(channel, ct);

        /// <summary>Creates a new channel via HTTP POST and returns the created entity.</summary>
        /// <param name="channel">The channel to create.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The created <see cref="Channel"/>.</returns>
        public Task<Channel> CreateChannelAsync(Channel channel, CancellationToken ct = default)
            => Client.Channels.CreateAsync(channel, ct);

        #endregion

        #region Locale

        /// <summary>Streams all locales, following HAL pagination automatically.</summary>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<Locale> StreamLocalesAsync(bool withCount = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<Locale>(_service, "/api/rest/v1/locales", PageQuery(withCount), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all locales as a materialised list.</summary>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="Locale"/> objects.</returns>
        public Task<List<Locale>> GetLocaleListFullAsync(bool withCount = false, CancellationToken ct = default)
            => StreamLocalesAsync(withCount, ct).ToListAsync(ct);

        /// <summary>Returns a single page of locales.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="LocaleList"/> with HAL navigation links.</returns>
        public Task<LocaleList> GetLocaleListAsync(int page = 1, int limit = 100, bool withCount = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetLocaleListAsync(PageQuery(withCount, page, limit), ct);
        }

        /// <summary>Returns a locale page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="LocaleList"/> with HAL navigation links.</returns>
        public async Task<LocaleList> GetLocaleListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/locales";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<Locale>(responseString, url);

            return new LocaleList { Links = links, Locales = items };
        }

        /// <summary>Returns a single locale by its code.</summary>
        /// <param name="localeCode">The locale code (e.g. <c>en_US</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="Locale"/>.</returns>
        public Task<Locale> GetLocaleAsync(string localeCode, CancellationToken ct = default)
            => Client.Locales.GetAsync(localeCode, ct);

        #endregion

        #region Currency

        /// <summary>Streams all currencies, following HAL pagination automatically.</summary>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<Currency> StreamCurrenciesAsync(bool withCount = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<Currency>(_service, "/api/rest/v1/currencies", PageQuery(withCount), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all currencies as a materialised list.</summary>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="Currency"/> objects.</returns>
        public Task<List<Currency>> GetCurrencyListFullAsync(bool withCount = false, CancellationToken ct = default)
            => StreamCurrenciesAsync(withCount, ct).ToListAsync(ct);

        /// <summary>Returns a single page of currencies.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="withCount">Include total item count in API response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="CurrencyList"/> with HAL navigation links.</returns>
        public Task<CurrencyList> GetCurrencyListAsync(int page = 1, int limit = 100, bool withCount = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetCurrencyListAsync(PageQuery(withCount, page, limit), ct);
        }

        /// <summary>Returns a currency page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="CurrencyList"/> with HAL navigation links.</returns>
        public async Task<CurrencyList> GetCurrencyListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/currencies";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<Currency>(responseString, url);

            return new CurrencyList { Links = links, Currencies = items };
        }

        /// <summary>Returns a single currency by its code.</summary>
        /// <param name="currencyCode">The ISO 4217 currency code (e.g. <c>EUR</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="Currency"/>.</returns>
        public Task<Currency> GetCurrencyAsync(string currencyCode, CancellationToken ct = default)
            => Client.Currencies.GetAsync(currencyCode, ct);

        #endregion

        #region Measurement family

        /// <summary>
        /// Returns the full list of measurement families.
        /// The Akeneo API returns all families in a single non-paginated array, so no paging is required.
        /// </summary>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>All <see cref="MeasurementFamily"/> objects defined in the catalog.</returns>
        public Task<List<MeasurementFamily>> GetMeasurementFamilyListAsync(CancellationToken ct = default)
            => Client.MeasurementFamilies.ListAsync(ct);

        /// <summary>
        /// Creates or updates measurement families in bulk via HTTP PATCH.
        /// The Akeneo API accepts an array of measurement family objects and returns an array of per-item status results.
        /// </summary>
        /// <param name="measurementFamilies">The list of measurement families to create or update.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>Response body string (JSON array with per-item status codes and errors).</returns>
        public Task<string> CreateOrUpdateMeasurementFamiliesAsync(List<MeasurementFamily> measurementFamilies, CancellationToken ct = default)
            => _service.HttpPatchAsync("/api/rest/v1/measurement-families", JsonSerializer.Serialize(measurementFamilies), ct);

        #endregion

    }
}
