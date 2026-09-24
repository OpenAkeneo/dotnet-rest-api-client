using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>
    /// Resolves <see cref="AkeneoClient"/> instances for named connections registered via
    /// <c>AddAkeneoClient(name, …)</c>. Each call returns a fresh, cheap client over an
    /// <see cref="IHttpClientFactory"/>-managed handler (so DNS/handler rotation works); the
    /// OAuth token is shared per connection via its <see cref="AkeneoTokenCache"/>.
    /// </summary>
    public interface IAkeneoClientFactory
    {
        /// <summary>Returns a client for the named connection (default: <c>"default"</c>).</summary>
        AkeneoClient Get(string name = AkeneoClientFactory.DefaultConnectionName);
    }

    internal sealed class AkeneoClientFactory : IAkeneoClientFactory
    {
        public const string DefaultConnectionName = "default";

        internal static string HttpClientName(string connection) => $"OpenAkeneo:{connection}";

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly AkeneoConnectionRegistry _registry;
        private readonly ILogger<AkeneoRestApiService>? _logger;

        public AkeneoClientFactory(
            IHttpClientFactory httpClientFactory,
            AkeneoConnectionRegistry registry,
            ILogger<AkeneoRestApiService>? logger = null)
        {
            _httpClientFactory = httpClientFactory;
            _registry = registry;
            _logger = logger;
        }

        public AkeneoClient Get(string name = DefaultConnectionName)
        {
            if (!_registry.TryGet(name, out var connection))
                throw new InvalidOperationException(
                    $"No Akeneo connection named '{name}' is registered. " +
                    $"Register it with services.AddAkeneoClient(\"{name}\", settings).");

            var httpClient = _httpClientFactory.CreateClient(HttpClientName(name));
            var service = new AkeneoRestApiService(httpClient, connection.Settings, _logger, connection.TokenCache);
            return new AkeneoClient(service);
        }
    }

    /// <summary>Named connections: settings plus the per-connection shared token cache.
    /// Populated from the DI-registered <see cref="AkeneoConnectionRegistration"/> descriptors
    /// when the singleton registry is first resolved.</summary>
    internal sealed class AkeneoConnectionRegistry
    {
        internal sealed record Connection(AkeneoRestApiSettings Settings, AkeneoTokenCache TokenCache);

        private readonly ConcurrentDictionary<string, Connection> _connections = new(StringComparer.Ordinal);

        public AkeneoConnectionRegistry(IEnumerable<AkeneoConnectionRegistration> registrations)
        {
            foreach (var r in registrations)
                _connections[r.Name] = new Connection(r.Settings, r.TokenCache);
        }

        public bool TryGet(string name, out Connection connection)
            => _connections.TryGetValue(name, out connection!);
    }

    /// <summary>One named-connection registration (a DI descriptor consumed by the registry).</summary>
    internal sealed record AkeneoConnectionRegistration(string Name, AkeneoRestApiSettings Settings, AkeneoTokenCache TokenCache);

    /// <summary>DI registration for the resource-oriented <see cref="AkeneoClient"/>.</summary>
    public static class AkeneoClientServiceCollectionExtensions
    {
        /// <summary>
        /// Registers a named Akeneo connection. Resolve clients via
        /// <see cref="IAkeneoClientFactory"/>; the connection named <c>"default"</c> also
        /// resolves as a plain <see cref="AkeneoClient"/> dependency.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="name">Connection name (e.g. <c>"default"</c>, <c>"sandbox"</c>).</param>
        /// <param name="settings">Connection settings.</param>
        public static IServiceCollection AddAkeneoClient(this IServiceCollection services, string name, AkeneoRestApiSettings settings)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(settings);
            settings.Validate();

            return services.AddAkeneoClientCore(name, settings, new AkeneoTokenCache());
        }

        /// <summary>
        /// Registers a named Akeneo connection from configuration (binds
        /// <see cref="AkeneoRestApiSettings"/> from <paramref name="configuration"/>).
        /// </summary>
        public static IServiceCollection AddAkeneoClient(this IServiceCollection services, string name, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            var settings = configuration.Get<AkeneoRestApiSettings>()
                ?? throw new InvalidOperationException($"Configuration for Akeneo connection '{name}' is empty or unbindable.");
            return services.AddAkeneoClient(name, settings);
        }

        /// <summary>Registers the default connection from configuration.</summary>
        public static IServiceCollection AddAkeneoClient(this IServiceCollection services, IConfiguration configuration)
            => services.AddAkeneoClient(AkeneoClientFactory.DefaultConnectionName, configuration);

        /// <summary>
        /// Shared wiring for named connections. <paramref name="tokenCache"/> lets the legacy
        /// <c>AddAkeneoClient(settings)</c> overload reuse ITS singleton cache so the flat
        /// <see cref="AkeneoContext"/> door and the <see cref="AkeneoClient"/> door share one token.
        /// </summary>
        internal static IServiceCollection AddAkeneoClientCore(this IServiceCollection services, string name, AkeneoRestApiSettings settings, AkeneoTokenCache tokenCache)
        {
            services.TryAddSingleton<AkeneoConnectionRegistry>();
            services.TryAddSingleton<IAkeneoClientFactory, AkeneoClientFactory>();
            // The default connection resolves directly as AkeneoClient.
            services.TryAddTransient(sp => sp.GetRequiredService<IAkeneoClientFactory>().Get());

            services.AddHttpClient(AkeneoClientFactory.HttpClientName(name));

            // Consumed by the registry singleton's constructor on first resolution.
            services.AddSingleton(new AkeneoConnectionRegistration(name, settings, tokenCache));

            return services;
        }
    }
}
