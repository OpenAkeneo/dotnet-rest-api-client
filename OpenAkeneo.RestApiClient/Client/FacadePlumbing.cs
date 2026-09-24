using System.Net;
using System.Runtime.CompilerServices;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>How a list endpoint continues to the next page.</summary>
    internal enum PaginationStrategy
    {
        /// <summary>
        /// Classic <c>page</c>/<c>limit</c> paging. Akeneo caps it at 10 000 items, so a walk that
        /// reaches the ceiling hands over to <see cref="SearchAfter"/> automatically — see
        /// <see cref="FacadePlumbing.TryAdvance"/>.
        /// </summary>
        PageNumber,

        /// <summary>Keyset paging via the <c>search_after</c> cursor extracted from the HAL <c>next</c> link.</summary>
        SearchAfter
    }

    /// <summary>
    /// THE single paginator and shared request plumbing behind every <see cref="AkeneoClient"/>
    /// resource. Both historical pagination bug classes (runaway loops, the 10k page ceiling)
    /// are guarded here, once, for all resources.
    /// </summary>
    internal static class FacadePlumbing
    {
        /// <summary>
        /// Akeneo's hard ceiling on page-number pagination. Beyond it the API returns 422 and
        /// directs callers to <c>search_after</c>.
        /// </summary>
        private const int PageOffsetCeiling = AkeneoContextHelpers.PageOffsetCeiling;

        /// <summary>Akeneo's own default <c>limit</c>, assumed when a query omits one.</summary>
        private const int DefaultPageSize = 100;

        // -------------------------------------------------------------------
        // Pagination
        // -------------------------------------------------------------------

        /// <summary>
        /// Mutates <paramref name="query"/> to address the next page. Returns <c>false</c> when
        /// there is no next page (loop-guard: missing next link, or a next link without a
        /// resolvable cursor, always terminates).
        /// </summary>
        internal static bool TryAdvance(Dictionary<string, string> query, PaginationStrategy strategy, HalLinks? links)
        {
            var nextHref = links?.Next?.Href;
            if (string.IsNullOrEmpty(nextHref))
                return false;

            // A PageNumber walk that has already handed over to keyset pagination (see below)
            // carries search_after in its query from then on, and must keep advancing the
            // cursor rather than falling back into the page-number branch.
            if (strategy == PaginationStrategy.SearchAfter || query.ContainsKey("search_after"))
            {
                var cursor = AkeneoContextHelpers.ExtractSearchAfter(nextHref);
                if (string.IsNullOrEmpty(cursor))
                    return false;
                // Loop-guard: a next link that echoes the cursor we just sent (stale/self-referential
                // server or proxy response) must terminate, not re-request the same page forever.
                if (query.TryGetValue("search_after", out var previous) && previous == cursor)
                    return false;
                query["search_after"] = cursor;
                return true;
            }

            var page = query.TryGetValue("page", out var raw) && int.TryParse(raw, out var n) ? n : 1;

            // Akeneo caps page-number pagination at PageOffsetCeiling items: requesting an
            // offset beyond it fails with 422 ("maximum number of pages"). When the NEXT page
            // would cross that ceiling, transparently switch this walk over to keyset
            // pagination, seeded from the cursor the server put on the current page's `next`
            // link. Callers that simply walk a listing to its end therefore never hit the cap
            // and never have to choose a pagination type -- which is what ProductQuery's
            // "pagination is handled by the client" contract promises.
            var limit = query.TryGetValue("limit", out var rawLimit) && int.TryParse(rawLimit, out var l) ? l : DefaultPageSize;
            if ((long)page * limit >= PageOffsetCeiling)
            {
                var cursor = AkeneoContextHelpers.ExtractSearchAfter(nextHref);
                if (string.IsNullOrEmpty(cursor))
                    // No cursor to hand over. Advancing by page number would 422 on the very
                    // next request, so stop cleanly at the ceiling instead. Endpoints that cap
                    // out are the ones that offer search_after, so this is the rare path.
                    return false;

                query.Remove("page");
                query["pagination_type"] = "search_after";
                query["search_after"] = cursor;
                return true;
            }

            query["page"] = (page + 1).ToString();
            return true;
        }

        /// <summary>Fetches one page and returns a <see cref="Page{T}"/> that knows how to continue.</summary>
        internal static Task<Page<T>> GetPageAsync<T>(
            IAkeneoRestApiService service,
            string path,
            Dictionary<string, string> query,
            PaginationStrategy strategy,
            CancellationToken ct)
            => GetPageAsync<T>(service, path, query, strategy, knownTotalCount: null, ct);

        /// <summary>
        /// Fetches one page. <paramref name="knownTotalCount"/> carries the count forward from the
        /// first page of a continuation chain: Akeneo does not reliably repeat <c>items_count</c> on
        /// every page, and <see cref="HalResponse{T}.ItemsCount"/> defaults to <c>0</c> when absent
        /// (indistinguishable from a genuinely empty result) — so continuation pages must not
        /// recompute <see cref="Page{T}.TotalCount"/> from their own response alone.
        /// </summary>
        private static async Task<Page<T>> GetPageAsync<T>(
            IAkeneoRestApiService service,
            string path,
            Dictionary<string, string> query,
            PaginationStrategy strategy,
            int? knownTotalCount,
            CancellationToken ct)
        {
            var url = path + AkeneoContextHelpers.BuildQueryString(query);
            var response = await service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var envelope = AkeneoContextHelpers.DeserializeOrThrow<HalResponse<T>>(response, url);
            var items = envelope.Embedded?.Items ?? new List<T>();

            int? totalCount = knownTotalCount ?? (query.TryGetValue("with_count", out var wc) && wc == "true"
                ? envelope.ItemsCount
                : null);

            Func<CancellationToken, Task<Page<T>>>? next = null;
            var nextQuery = new Dictionary<string, string>(query);
            if (TryAdvance(nextQuery, strategy, envelope.Links))
                next = ct2 => GetPageAsync<T>(service, path, nextQuery, strategy, totalCount, ct2);

            return new Page<T>(items, totalCount, next);
        }

        /// <summary>Streams all items across all pages, lazily, using <paramref name="strategy"/>.</summary>
        internal static async IAsyncEnumerable<T> StreamAsync<T>(
            IAkeneoRestApiService service,
            string path,
            Dictionary<string, string> query,
            PaginationStrategy strategy,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            // IAsyncEnumerable<T> must be safely re-enumerable: each GetAsyncEnumerator() call
            // (e.g. a caller doing `await seq.CountAsync()` then `await foreach (... in seq)`)
            // has to replay from page 1, not resume wherever a PRIOR enumeration left off. Since
            // this method is an async iterator, any state captured directly in its parameters is
            // shared by the compiler-generated state machine across enumerations — so we copy the
            // caller's dictionary into a local one now, mirroring what GetPageAsync already does
            // for its own continuation snapshots.
            var localQuery = new Dictionary<string, string>(query);

            while (true)
            {
                var url = path + AkeneoContextHelpers.BuildQueryString(localQuery);
                var response = await service.HttpGetAsync(url, ct).ConfigureAwait(false);
                var envelope = AkeneoContextHelpers.DeserializeOrThrow<HalResponse<T>>(response, url);

                if (envelope.Embedded?.Items is { } items)
                    foreach (var item in items)
                        yield return item;

                if (!TryAdvance(localQuery, strategy, envelope.Links))
                    yield break;
            }
        }

        // -------------------------------------------------------------------
        // Single-entity plumbing
        // -------------------------------------------------------------------

        internal static async Task<T> GetAsync<T>(IAkeneoRestApiService service, string url, CancellationToken ct)
        {
            var response = await service.HttpGetAsync(url, ct).ConfigureAwait(false);
            return AkeneoContextHelpers.DeserializeOrThrow<T>(response, url);
        }

        /// <summary>The .NET-idiomatic existence check: <c>null</c> on 404 instead of an exception.</summary>
        internal static async Task<T?> GetOrDefaultAsync<T>(IAkeneoRestApiService service, string url, CancellationToken ct)
            where T : class
        {
            try
            {
                return await GetAsync<T>(service, url, ct).ConfigureAwait(false);
            }
            catch (AkeneoApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        /// <summary>
        /// PATCH-upsert then fetch: Akeneo returns 201 (create) or 204 (update) with no reliable
        /// body, so the definitive post-patch state is always re-read.
        /// </summary>
        internal static async Task<T> UpsertAsync<T>(
            IAkeneoRestApiService service, string url, string body, Func<CancellationToken, Task<T>> fetch, CancellationToken ct)
        {
            await service.HttpPatchWithStatusAsync(url, body, ct).ConfigureAwait(false);
            return await fetch(ct).ConfigureAwait(false);
        }

        internal static Task DeleteAsync(IAkeneoRestApiService service, string url, CancellationToken ct)
            => service.HttpDeleteAsync(url, ct);

        /// <summary>Escapes a code that may legitimately contain <c>/</c> path segments (media-file codes).</summary>
        internal static string EscapeSegmentedCode(string code)
            => string.Join("/", code.Split('/').Select(Uri.EscapeDataString));

        /// <summary>
        /// Buffers a stream into memory. Multipart uploads must be replayable for the 429/408
        /// retry policy, so stream overloads buffer before sending.
        /// </summary>
        internal static async Task<byte[]> BufferAsync(Stream content, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(content);
            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, ct).ConfigureAwait(false);
            return buffer.ToArray();
        }
    }
}
