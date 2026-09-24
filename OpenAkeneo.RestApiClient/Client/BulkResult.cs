using System.Collections;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// The outcome of an <c>UpsertManyAsync</c> call: one <see cref="BulkItemResult"/> per
    /// submitted item, in order. A bulk call does <b>not</b> throw for individual rejections —
    /// check <see cref="AllSucceeded"/> / <see cref="Failures"/>.
    /// </summary>
    public sealed class BulkResult : IReadOnlyList<BulkItemResult>
    {
        private readonly IReadOnlyList<BulkItemResult> _items;

        internal BulkResult(IReadOnlyList<BulkItemResult> items) => _items = items;

        /// <summary>True when every item was created (201) or updated (204).</summary>
        public bool AllSucceeded => _items.All(i => i.Succeeded);

        /// <summary>The rejected items (typically 422 with <see cref="BulkItemResult.Message"/>/<see cref="BulkItemResult.Errors"/>).</summary>
        public IEnumerable<BulkItemResult> Failures => _items.Where(i => !i.Succeeded);

        /// <inheritdoc/>
        public int Count => _items.Count;

        /// <inheritdoc/>
        public BulkItemResult this[int index] => _items[index];

        /// <inheritdoc/>
        public IEnumerator<BulkItemResult> GetEnumerator() => _items.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
