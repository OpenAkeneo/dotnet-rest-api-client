using System.Collections;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// One page of a paginated Akeneo listing. Enumerate it for the items; call
    /// <see cref="GetNextAsync"/> to continue — the page knows its own continuation strategy
    /// (page number or <c>search_after</c> cursor), so callers never handle either.
    /// </summary>
    public sealed class Page<T> : IReadOnlyList<T>
    {
        private readonly IReadOnlyList<T> _items;
        private readonly Func<CancellationToken, Task<Page<T>>>? _next;

        internal Page(IReadOnlyList<T> items, int? totalCount, Func<CancellationToken, Task<Page<T>>>? next)
        {
            _items = items;
            TotalCount = totalCount;
            _next = next;
        }

        /// <summary>Total item count across all pages — populated only when the query asked for <c>WithCount</c>.</summary>
        public int? TotalCount { get; }

        /// <summary>Whether a further page exists.</summary>
        public bool HasNext => _next is not null;

        /// <summary>Fetches the next page, or returns <c>null</c> when this was the last one.</summary>
        public async Task<Page<T>?> GetNextAsync(CancellationToken ct = default)
            => _next is null ? null : await _next(ct).ConfigureAwait(false);

        /// <inheritdoc/>
        public int Count => _items.Count;

        /// <inheritdoc/>
        public T this[int index] => _items[index];

        /// <inheritdoc/>
        public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
