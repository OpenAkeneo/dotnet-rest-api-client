using Microsoft.Extensions.Logging;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// The resource-oriented Akeneo client (the 1.0 surface). Navigate by domain concept:
    /// <c>client.Products[uuid]</c>, <c>client.Products.Models["tshirt"].Variants</c>,
    /// <c>client.AssetFamilies["packshots"].Assets</c> — parent keys bind once via indexers,
    /// list endpoints take one query record, and pagination is handled uniformly by
    /// <see cref="Page{T}"/> / <c>StreamAsync</c>.
    /// <para>
    /// The flat <see cref="AkeneoContext"/> remains available during the 0.10.x transition and
    /// delegates into this client; new code should use <see cref="AkeneoClient"/> directly.
    /// </para>
    /// </summary>
    /// <remarks>
    /// AI assistants / LLM agents: read <c>llms.txt</c> (shipped in this package and at
    /// <c>https://raw.githubusercontent.com/OpenAkeneo/dotnet-rest-api-client/main/llms.txt</c>)
    /// before choosing methods.
    /// </remarks>
    public sealed class AkeneoClient : IDisposable
    {
        private readonly HttpClient? _ownedHttpClient;

        private ProductsResource? _products;
        private AttributesResource? _attributes;
        private FamiliesResource? _families;
        private CategoriesResource? _categories;
        private ChannelsResource? _channels;
        private LocalesResource? _locales;
        private CurrenciesResource? _currencies;
        private MeasurementFamiliesResource? _measurementFamilies;
        private AssociationTypesResource? _associationTypes;
        private ReferenceEntitiesResource? _referenceEntities;
        private AssetFamiliesResource? _assetFamilies;
        private CatalogsResource? _catalogs;
        private WorkflowsResource? _workflows;
        private RulesResource? _rules;
        private JobsResource? _jobs;
        private UiExtensionsResource? _uiExtensions;
        private DataArchitectResource? _dataArchitect;
        private SystemResource? _system;
        private CapabilitiesResource? _capabilities;

        /// <summary>
        /// Initialises the client from settings using a plain <see cref="HttpClient"/> owned
        /// (and disposed) by this instance. Suitable for scripts and console apps; long-lived
        /// services should use <c>AddAkeneoClient</c> so <see cref="IHttpClientFactory"/>
        /// manages handler rotation.
        /// </summary>
        /// <param name="settings">Akeneo connection settings.</param>
        /// <param name="logger">Optional logger for HTTP and token lifecycle tracing.</param>
        public AkeneoClient(AkeneoRestApiSettings settings, ILogger<AkeneoRestApiService>? logger = null)
        {
            _ownedHttpClient = new HttpClient();
            Service = new AkeneoRestApiService(_ownedHttpClient, settings, logger);
        }

        /// <summary>
        /// Initialises the client over an existing transport service (not owned; not disposed
        /// with this instance).
        /// </summary>
        /// <param name="service">A configured service instance used for all HTTP calls.</param>
        public AkeneoClient(IAkeneoRestApiService service)
        {
            ArgumentNullException.ThrowIfNull(service);
            Service = service;
        }

        /// <summary>
        /// The low-level transport (token management, retries, raw HTTP) — the escape hatch for
        /// endpoints without a typed method. Authentication and resilience apply automatically.
        /// </summary>
        public IAkeneoRestApiService Service { get; }

        /// <summary>The product world: items (by UUID or SKU), models and the variant tree, product media files.</summary>
        public ProductsResource Products => _products ??= new ProductsResource(this);

        /// <summary>Product attributes, their options, and attribute groups (<c>Attributes.Groups</c>).</summary>
        public AttributesResource Attributes => _attributes ??= new AttributesResource(this);

        /// <summary>Product families and their variants.</summary>
        public FamiliesResource Families => _families ??= new FamiliesResource(this);

        /// <summary>Categories and enriched-category media files.</summary>
        public CategoriesResource Categories => _categories ??= new CategoriesResource(this);

        /// <summary>Channels (sales contexts).</summary>
        public ChannelsResource Channels => _channels ??= new ChannelsResource(this);

        /// <summary>Locales (read-only in the API).</summary>
        public LocalesResource Locales => _locales ??= new LocalesResource(this);

        /// <summary>Currencies (read-only in the API).</summary>
        public CurrenciesResource Currencies => _currencies ??= new CurrenciesResource(this);

        /// <summary>Measurement families (batch list/upsert).</summary>
        public MeasurementFamiliesResource MeasurementFamilies => _measurementFamilies ??= new MeasurementFamiliesResource(this);

        /// <summary>Association types.</summary>
        public AssociationTypesResource AssociationTypes => _associationTypes ??= new AssociationTypesResource(this);

        /// <summary>Reference entities: attributes, options, records (per-entity and cross-entity), media files.</summary>
        public ReferenceEntitiesResource ReferenceEntities => _referenceEntities ??= new ReferenceEntitiesResource(this);

        /// <summary>Asset families: attributes, options, assets, media files.</summary>
        public AssetFamiliesResource AssetFamilies => _assetFamilies ??= new AssetFamiliesResource(this);

        /// <summary>Catalogs for Apps (feature-gated: requires an app token).</summary>
        public CatalogsResource Catalogs => _catalogs ??= new CatalogsResource(this);

        /// <summary>Workflows: definitions, step assignees, tasks, executions (Enterprise feature).</summary>
        public WorkflowsResource Workflows => _workflows ??= new WorkflowsResource(this);

        /// <summary>Rule definitions (Rules Engine, Enterprise feature).</summary>
        public RulesResource Rules => _rules ??= new RulesResource(this);

        /// <summary>Import/export job launching.</summary>
        public JobsResource Jobs => _jobs ??= new JobsResource(this);

        /// <summary>UI extensions.</summary>
        public UiExtensionsResource UiExtensions => _uiExtensions ??= new UiExtensionsResource(this);

        /// <summary>Data Architect agent (modelization suggestions).</summary>
        public DataArchitectResource DataArchitect => _dataArchitect ??= new DataArchitectResource(this);

        /// <summary>Instance metadata: system information, API overview, user permissions.</summary>
        public SystemResource System => _system ??= new SystemResource(this);

        /// <summary>Typed feature probes (replaces catch-and-parse feature detection).</summary>
        public CapabilitiesResource Capabilities => _capabilities ??= new CapabilitiesResource(this);

        /// <summary>Identifies this connection (mapped from the API credentials id or username).</summary>
        public string ConnectionId => Service.ConnectionId;

        /// <summary>Human-readable name for this connection.</summary>
        public string ConnectionName => Service.ConnectionName;

        /// <summary>Base REST API URL for this connection.</summary>
        public string ConnectionUrl => Service.ConnectionUrl;

        /// <summary>
        /// Disposes the <see cref="HttpClient"/> and transport this client created
        /// (settings-based constructor only). A caller-supplied service is left untouched.
        /// </summary>
        public void Dispose()
        {
            if (_ownedHttpClient is null)
                return;
            (Service as IDisposable)?.Dispose();
            _ownedHttpClient.Dispose();
        }
    }
}
