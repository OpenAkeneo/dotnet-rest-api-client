using System.Collections.Concurrent;
using System.Net;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>Optional Akeneo features whose availability depends on the tenant's plan/token.</summary>
    public enum Feature
    {
        /// <summary>Catalogs for Apps (requires an app token).</summary>
        CatalogsForApps,

        /// <summary>Workflows (Enterprise). Also gates product drafts/proposals.</summary>
        Workflows,

        /// <summary>Rules Engine (Enterprise).</summary>
        RulesEngine,

        /// <summary>Reference entities (Enterprise).</summary>
        ReferenceEntities,

        /// <summary>Asset Manager (Enterprise).</summary>
        AssetManager,

        /// <summary>UI extensions.</summary>
        UiExtensions,

        /// <summary>Data Architect agent (modelization suggestions).</summary>
        DataArchitect
    }

    /// <summary>
    /// Feature probes: replaces catch-and-parse-message feature detection with a typed check.
    /// Probes issue one cheap list request per feature and cache the result for the client's lifetime.
    /// </summary>
    public sealed class CapabilitiesResource
    {
        private static readonly IReadOnlyDictionary<Feature, string> ProbeUrls = new Dictionary<Feature, string>
        {
            [Feature.CatalogsForApps] = "/api/rest/v1/catalogs?page=1&limit=1",
            [Feature.Workflows] = "/api/rest/v1/workflows?page=1&limit=1",
            [Feature.RulesEngine] = "/api/rest/v1/rule-definitions?page=1&limit=1",
            [Feature.ReferenceEntities] = "/api/rest/v1/reference-entities",
            [Feature.AssetManager] = "/api/rest/v1/asset-families",
            [Feature.UiExtensions] = "/api/rest/v1/ui-extensions",
            [Feature.DataArchitect] = "/api/rest/v1/data-model-designer/modelization-suggestions?page=1&limit=1"
        };

        private readonly AkeneoClient _client;
        private readonly ConcurrentDictionary<Feature, bool> _cache = new();

        internal CapabilitiesResource(AkeneoClient client) => _client = client;

        /// <summary>
        /// Whether the tenant/token can use <paramref name="feature"/>. The result is cached for
        /// this client instance; a licensing change requires a new client to re-probe.
        /// </summary>
        public async Task<bool> HasAsync(Feature feature, CancellationToken ct = default)
        {
            if (_cache.TryGetValue(feature, out var cached))
                return cached;

            bool available;
            try
            {
                await _client.Service.HttpGetAsync(ProbeUrls[feature], ct).ConfigureAwait(false);
                available = true;
            }
            catch (AkeneoApiException ex) when (ex.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound
                or HttpStatusCode.Unauthorized or HttpStatusCode.NotAcceptable)
            {
                available = false;
            }

            _cache[feature] = available;
            return available;
        }
    }
}
