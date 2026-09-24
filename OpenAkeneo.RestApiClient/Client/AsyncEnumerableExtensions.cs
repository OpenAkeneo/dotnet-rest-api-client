namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// Minimal LINQ-style helpers for <see cref="IAsyncEnumerable{T}"/> so materialising a
    /// stream needs no extra package (`await client.Products.StreamAsync(q).ToListAsync(ct)`).
    /// </summary>
    public static class AkeneoAsyncEnumerableExtensions
    {
        /// <summary>Materialises the stream into a list.</summary>
        public static async Task<List<T>> ToListAsync<T>(this IAsyncEnumerable<T> source, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(source);
            var list = new List<T>();
            await foreach (var item in source.WithCancellation(ct).ConfigureAwait(false))
                list.Add(item);
            return list;
        }

        /// <summary>Counts the items in the stream (enumerates it fully).</summary>
        public static async Task<int> CountAsync<T>(this IAsyncEnumerable<T> source, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(source);
            var count = 0;
            await foreach (var _ in source.WithCancellation(ct).ConfigureAwait(false))
                count++;
            return count;
        }

        /// <summary>Returns the first item, or <c>default</c> when the stream is empty.</summary>
        public static async Task<T?> FirstOrDefaultAsync<T>(this IAsyncEnumerable<T> source, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(source);
            await foreach (var item in source.WithCancellation(ct).ConfigureAwait(false))
                return item;
            return default;
        }
    }
}
