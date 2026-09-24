using System.Text;
using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// Shared implementation of Akeneo's batch PATCH formats, used by both the
    /// <see cref="AkeneoClient"/> facade (<c>UpsertManyAsync</c>) and the flat
    /// <see cref="AkeneoContext"/> bulk methods. Chunks by 100 (the API's cap) and renumbers
    /// result lines to absolute positions across chunks.
    /// </summary>
    internal static class BulkOperations
    {
        internal const int ChunkSize = 100;
        internal const string CollectionContentType = "application/vnd.akeneo.collection+json";

        /// <summary>Newline-delimited JSON batch (most resources).</summary>
        internal static async Task<List<BulkItemResult>> UpsertNdjsonAsync<T>(
            IAkeneoRestApiService service, string url, IEnumerable<T> items, CancellationToken ct)
        {
            var results = new List<BulkItemResult>();
            var offset = 0;

            foreach (var chunk in items.Chunk(ChunkSize))
            {
                var body = new StringBuilder();
                foreach (var item in chunk)
                    body.AppendLine(JsonSerializer.Serialize(item));

                var response = await service.HttpPatchAsync(url, body.ToString(), CollectionContentType, ct).ConfigureAwait(false);

                var lines = response.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                for (var i = 0; i < lines.Length; i++)
                {
                    var result = AkeneoContextHelpers.DeserializeOrThrow<BulkItemResult>(lines[i], url);
                    // Same fallback as the JSON-array path below: not every endpoint echoes a line
                    // number on each NDJSON response line. Without this, a chunk whose results all
                    // omit "line" collapses onto Line == offset for every item, misattributing
                    // failures to the wrong original item.
                    if (result.Line == 0)
                        result.Line = offset + i + 1;
                    else
                        result.Line += offset;
                    results.Add(result);
                }

                offset += chunk.Length;
            }

            return results;
        }

        /// <summary>JSON-array batch (reference-entity records and assets).</summary>
        internal static async Task<List<BulkItemResult>> UpsertJsonArrayAsync<T>(
            IAkeneoRestApiService service, string url, IEnumerable<T> items, CancellationToken ct)
        {
            var results = new List<BulkItemResult>();
            var offset = 0;

            foreach (var chunk in items.Chunk(ChunkSize))
            {
                var body = JsonSerializer.Serialize(chunk);
                var response = await service.HttpPatchAsync(url, body, ct).ConfigureAwait(false);

                var chunkResults = AkeneoContextHelpers.DeserializeOrThrow<List<BulkItemResult>>(response, url);
                for (var i = 0; i < chunkResults.Count; i++)
                {
                    // These endpoints do not return a line number — synthesise an absolute one.
                    if (chunkResults[i].Line == 0)
                        chunkResults[i].Line = offset + i + 1;
                    else
                        chunkResults[i].Line += offset;
                }
                results.AddRange(chunkResults);

                offset += chunk.Length;
            }

            return results;
        }
    }
}
