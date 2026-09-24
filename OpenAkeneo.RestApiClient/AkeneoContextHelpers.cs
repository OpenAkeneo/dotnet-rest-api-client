using OpenAkeneo.RestApiClient.Models;
using System.Net;
using System.Text.Json;

namespace OpenAkeneo.RestApiClient
{
    internal static class AkeneoContextHelpers
    {
        /// <summary>
        /// Validates that <paramref name="page"/> is at least 1 and <paramref name="limit"/> is between 1 and 100 (inclusive).
        /// Also rejects a <paramref name="page"/>/<paramref name="limit"/> combination that addresses an item
        /// beyond Akeneo's 10 000-item page-pagination ceiling, which the API answers with a 422.
        /// </summary>
        internal static void ValidatePagination(int page, int limit)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(page, nameof(page));
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit, nameof(limit));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, 100, nameof(limit));

            // Fail locally, with a message that names the way out, rather than letting the
            // request go to Akeneo only to come back as an opaque 422. Callers that need to go
            // past the ceiling should stream (keyset pagination) instead of asking for a page
            // number: the streaming methods have no such limit.
            if ((long)page * limit > PageOffsetCeiling)
                throw new ArgumentOutOfRangeException(nameof(page), page,
                    $"Akeneo caps page-number pagination at {PageOffsetCeiling:N0} items (page * limit), and "
                    + $"page {page} with limit {limit} addresses item {(long)page * limit:N0}. "
                    + "Use a streaming method (search_after keyset pagination) to read beyond that ceiling.");
        }

        /// <summary>
        /// Akeneo's hard ceiling on page-number pagination: <c>page * limit</c> may not exceed 10 000 items.
        /// </summary>
        internal const int PageOffsetCeiling = 10_000;

        /// <summary>
        /// Validates that <paramref name="limit"/> is between 1 and 100 (inclusive).
        /// Used by endpoints that paginate via <c>search_after</c> and have no page number.
        /// </summary>
        internal static void ValidateLimit(int limit)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit, nameof(limit));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, 100, nameof(limit));
        }

        /// <summary>
        /// Validates a caller-supplied raw query dictionary against the page-pagination ceiling.
        /// The <c>Dictionary&lt;string, string&gt;</c> list overloads pass query parameters straight
        /// through, so a hand-written <c>page</c> would otherwise reach Akeneo as the same 422 the
        /// typed overloads already prevent. Only page-number requests are checked: a dictionary
        /// carrying <c>search_after</c> or <c>pagination_type=search_after</c> is keyset-paginated
        /// and has no ceiling.
        /// </summary>
        internal static void ValidateRawQueryPagination(Dictionary<string, string>? queryParameters)
        {
            if (queryParameters == null) return;

            if (queryParameters.ContainsKey("search_after")) return;
            if (queryParameters.TryGetValue("pagination_type", out var type)
                && string.Equals(type, "search_after", StringComparison.OrdinalIgnoreCase)) return;

            if (!queryParameters.TryGetValue("page", out var rawPage)
                || !int.TryParse(rawPage, out var page)) return;

            var limit = queryParameters.TryGetValue("limit", out var rawLimit)
                && int.TryParse(rawLimit, out var parsedLimit) ? parsedLimit : 100;

            if ((long)page * limit > PageOffsetCeiling)
                throw new ArgumentOutOfRangeException(nameof(queryParameters), page,
                    $"Akeneo caps page-number pagination at {PageOffsetCeiling:N0} items (page * limit), and "
                    + $"page {page} with limit {limit} addresses item {(long)page * limit:N0}. "
                    + "Use a streaming method (search_after keyset pagination) to read beyond that ceiling.");
        }

        /// <summary>
        /// Builds a URL query string (including the leading '?') from a dictionary of parameters.
        /// Returns an empty string when the dictionary is null or empty.
        /// </summary>
        internal static string BuildQueryString(Dictionary<string, string>? queryParameters)
        {
            if (queryParameters == null || queryParameters.Count == 0)
                return string.Empty;

            return "?" + string.Join("&", queryParameters.Select(
                x => $"{Uri.EscapeDataString(x.Key)}={Uri.EscapeDataString(x.Value)}"));
        }

        /// <summary>
        /// Deserializes <paramref name="responseString"/> to <typeparamref name="T"/>.
        /// Throws <see cref="AkeneoApiException"/> with a clear message when the JSON is null, empty, or malformed.
        /// </summary>
        internal static T DeserializeOrThrow<T>(string responseString, string requestUrl)
        {
            try
            {
                return JsonSerializer.Deserialize<T>(responseString)
                    ?? throw new AkeneoApiException(requestUrl, "GET", HttpStatusCode.OK, "Empty or null JSON response");
            }
            catch (JsonException ex)
            {
                throw new AkeneoApiException(requestUrl, "GET", HttpStatusCode.OK,
                    $"Failed to parse Akeneo response: {ex.Message}", responseString, innerException: ex);
            }
        }

        /// <summary>
        /// Extracts the <c>search_after</c> cursor value from a HAL <c>next</c> link URL.
        /// Returns <c>null</c> when the URL carries no cursor.
        /// </summary>
        internal static string? ExtractSearchAfter(string url)
        {
            var idx = url.IndexOf("search_after=", StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return null;
            idx += "search_after=".Length;
            var end = url.IndexOf('&', idx);
            return Uri.UnescapeDataString(end < 0 ? url[idx..] : url[idx..end]);
        }

        /// <summary>
        /// Extracts the trailing path segment from a <c>Location</c> header value (absolute or
        /// relative), e.g. the server-generated UUID of a created resource. Returns <c>null</c>
        /// when no segment can be resolved.
        /// </summary>
        internal static string? ExtractLastPathSegment(string? location)
        {
            if (string.IsNullOrEmpty(location))
                return null;

            // Work on the raw string rather than Uri.AbsolutePath: on Unix a leading-slash value
            // parses as an absolute file: URI whose AbsolutePath neither strips the query nor
            // unescapes, so query/fragment stripping and unescaping are done manually here to keep
            // behaviour identical across platforms.
            var path = location;

            // Drop scheme://host for genuine http(s) absolute URLs, keeping only the path onward.
            if (Uri.TryCreate(location, UriKind.Absolute, out var abs)
                && (abs.Scheme == Uri.UriSchemeHttp || abs.Scheme == Uri.UriSchemeHttps))
            {
                path = abs.AbsolutePath;
            }

            var stopIdx = path.IndexOfAny(new[] { '?', '#' });
            if (stopIdx >= 0)
                path = path[..stopIdx];
            path = path.TrimEnd('/');

            var idx = path.LastIndexOf('/');
            var segment = path[(idx + 1)..];
            return string.IsNullOrEmpty(segment) ? null : Uri.UnescapeDataString(segment);
        }

        /// <summary>
        /// Deserializes a HAL response string and extracts the embedded "items" array as a typed list
        /// in a single deserialization pass. Returns an empty list when no embedded items are present.
        /// </summary>
        internal static (HalLinks? Links, List<T> Items) ParseHalResponse<T>(string responseString, string requestUrl)
        {
            var responseJson = DeserializeOrThrow<HalResponse<T>>(responseString, requestUrl);
            return (responseJson.Links, responseJson.Embedded?.Items ?? new List<T>());
        }
    }
}
