using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>Rule definitions (Rules Engine, Enterprise). Caution: an enabled rule executes against real catalog data.</summary>
    public sealed class RulesResource
    {
        private const string Path = "/api/rest/v1/rule-definitions";

        private readonly AkeneoClient _client;

        internal RulesResource(AkeneoClient client) => _client = client;

        /// <summary>A handle on one rule by its code.</summary>
        public RuleHandle this[string code]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(code);
                return new RuleHandle(_client, code);
            }
        }

        /// <summary>Returns one page of rule definitions; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<RuleDefinition>> ListAsync(RuleQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new RuleQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<RuleDefinition>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all matching rule definitions lazily across all pages.</summary>
        public IAsyncEnumerable<RuleDefinition> StreamAsync(RuleQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new RuleQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<RuleDefinition>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>
        /// Creates or REPLACES one rule via PUT (unlike the PATCH-merge semantics elsewhere,
        /// the whole rule is replaced), then returns the refreshed entity.
        /// </summary>
        public async Task<RuleDefinition> UpsertAsync(RuleDefinition rule, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(rule);
            ArgumentException.ThrowIfNullOrEmpty(rule.Code);
            var url = $"{Path}/{Uri.EscapeDataString(rule.Code)}";
            await _client.Service.HttpPutAsync(url, JsonSerializer.Serialize(rule), ct).ConfigureAwait(false);
            return await FacadePlumbing.GetAsync<RuleDefinition>(_client.Service, url, ct).ConfigureAwait(false);
        }
    }

    /// <summary>One rule definition by code.</summary>
    public readonly struct RuleHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _code;

        internal RuleHandle(AkeneoClient client, string code)
        {
            _client = client;
            _code = code;
        }

        private string Url => $"/api/rest/v1/rule-definitions/{Uri.EscapeDataString(_code)}";

        /// <summary>Fetches the rule; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<RuleDefinition> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<RuleDefinition>(_client.Service, Url, ct);

        /// <summary>Fetches the rule, or <c>null</c> when it does not exist.</summary>
        public Task<RuleDefinition?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<RuleDefinition>(_client.Service, Url, ct);
    }

    /// <summary>Import/export job launching.</summary>
    public sealed class JobsResource
    {
        private readonly AkeneoClient _client;

        internal JobsResource(AkeneoClient client) => _client = client;

        /// <summary>An export job by its code.</summary>
        public JobLauncher Exports(string code)
        {
            ArgumentException.ThrowIfNullOrEmpty(code);
            return new JobLauncher(_client, "export", code);
        }

        /// <summary>An import job by its code.</summary>
        public JobLauncher Imports(string code)
        {
            ArgumentException.ThrowIfNullOrEmpty(code);
            return new JobLauncher(_client, "import", code);
        }
    }

    /// <summary>Launches one import or export job.</summary>
    public readonly struct JobLauncher
    {
        private readonly AkeneoClient _client;
        private readonly string _kind;
        private readonly string _code;

        internal JobLauncher(AkeneoClient client, string kind, string code)
        {
            _client = client;
            _kind = kind;
            _code = code;
        }

        /// <summary>Launches the job and returns the new execution reference.</summary>
        /// <param name="isDryRun">Run without committing changes.</param>
        /// <param name="importMode">Optional import-mode override (import jobs only, e.g. <c>"add_or_update"</c>).</param>
        /// <param name="ct">Cancellation token.</param>
        public async Task<JobExecutionResult> LaunchAsync(bool isDryRun = false, string? importMode = null, CancellationToken ct = default)
        {
            var url = $"/api/rest/v1/jobs/{_kind}/{Uri.EscapeDataString(_code)}";
            var body = new Dictionary<string, object> { ["is_dry_run"] = isDryRun };
            if (!string.IsNullOrEmpty(importMode))
                body["import_mode"] = importMode;
            var response = await _client.Service.HttpPostAsync(url, JsonSerializer.Serialize(body), ct).ConfigureAwait(false);
            return AkeneoContextHelpers.DeserializeOrThrow<JobExecutionResult>(response, url);
        }
    }

    /// <summary>UI extensions (feature/plan-gated).</summary>
    public sealed class UiExtensionsResource
    {
        private const string Path = "/api/rest/v1/ui-extensions";

        private readonly AkeneoClient _client;

        internal UiExtensionsResource(AkeneoClient client) => _client = client;

        /// <summary>A handle on one extension by its UUID.</summary>
        public UiExtensionHandle this[string uuid]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(uuid);
                return new UiExtensionHandle(_client, uuid);
            }
        }

        /// <summary>Returns all extensions (the endpoint returns a bare array, not a HAL page).</summary>
        public Task<List<Extension>> ListAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<List<Extension>>(_client.Service, Path, ct);

        /// <summary>Creates a new extension and returns the created entity (with its server-assigned UUID).</summary>
        public async Task<Extension> CreateAsync(Extension extension, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(extension);
            var response = await _client.Service.HttpPostAsync(Path, JsonSerializer.Serialize(extension), ct).ConfigureAwait(false);
            return AkeneoContextHelpers.DeserializeOrThrow<Extension>(response, Path);
        }
    }

    /// <summary>One UI extension by UUID.</summary>
    public readonly struct UiExtensionHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _uuid;

        internal UiExtensionHandle(AkeneoClient client, string uuid)
        {
            _client = client;
            _uuid = uuid;
        }

        private string Url => $"/api/rest/v1/ui-extensions/{Uri.EscapeDataString(_uuid)}";

        /// <summary>Updates the extension and returns the updated entity.</summary>
        public async Task<Extension> UpsertAsync(Extension extension, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(extension);
            var response = await _client.Service.HttpPatchAsync(Url, JsonSerializer.Serialize(extension), ct).ConfigureAwait(false);
            return AkeneoContextHelpers.DeserializeOrThrow<Extension>(response, Url);
        }

        /// <summary>Updates an sdk_script extension with a file upload; string fields use the API's multipart names.</summary>
        public Task<string> UpdateWithFileAsync(byte[] fileBytes, string fileName, IReadOnlyDictionary<string, string>? fields = null, string contentType = "text/javascript", CancellationToken ct = default)
            => _client.Service.HttpPostMultipartForBodyAsync(Url, "file", fileBytes, fileName, contentType, fields, ct);

        /// <summary>Deletes the extension.</summary>
        public Task DeleteAsync(CancellationToken ct = default)
            => FacadePlumbing.DeleteAsync(_client.Service, Url, ct);
    }

    /// <summary>Data Architect agent (modelization suggestions; frontier endpoints — raw JSON in/out).</summary>
    public sealed class DataArchitectResource
    {
        private const string Base = "/api/rest/v1/data-model-designer";

        private readonly AkeneoClient _client;

        internal DataArchitectResource(AkeneoClient client) => _client = client;

        /// <summary>Returns one page of modelization suggestions.</summary>
        public Task<Page<ModelizationSuggestion>> ListSuggestionsAsync(int pageSize = 100, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(1, pageSize);
            var parameters = new Dictionary<string, string> { ["page"] = "1", ["limit"] = pageSize.ToString() };
            return FacadePlumbing.GetPageAsync<ModelizationSuggestion>(_client.Service, Base + "/modelization-suggestions", parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Fetches one suggestion by UUID.</summary>
        public Task<ModelizationSuggestion> GetSuggestionAsync(string uuid, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(uuid);
            return FacadePlumbing.GetAsync<ModelizationSuggestion>(_client.Service, $"{Base}/modelization-suggestion/{Uri.EscapeDataString(uuid)}", ct);
        }

        /// <summary>Submits an attribute modelization suggestion (raw JSON body per the API reference).</summary>
        public Task<string> SuggestAttributeAsync(string requestJson, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(requestJson);
            return _client.Service.HttpPostAsync($"{Base}/modelization-suggestion/attribute", requestJson, ct);
        }

        /// <summary>Approves a suggestion, optionally overriding attribute properties (raw JSON).</summary>
        public Task<string> ApproveSuggestionAsync(string uuid, string? overridesJson = null, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(uuid);
            return _client.Service.HttpPostAsync($"{Base}/modelization-suggestion/{Uri.EscapeDataString(uuid)}/approve", overridesJson, (Dictionary<string, string>?)null, ct);
        }

        /// <summary>Declines a suggestion.</summary>
        public Task DeclineSuggestionAsync(string uuid, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(uuid);
            return _client.Service.HttpPostAsync($"{Base}/modelization-suggestion/{Uri.EscapeDataString(uuid)}/decline", null, (Dictionary<string, string>?)null, ct);
        }
    }

    /// <summary>Instance metadata: system information, API overview, user permissions.</summary>
    public sealed class SystemResource
    {
        private readonly AkeneoClient _client;

        internal SystemResource(AkeneoClient client) => _client = client;

        /// <summary>Fetches system information (version, edition).</summary>
        public Task<SystemInformation> GetInformationAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<SystemInformation>(_client.Service, "/api/rest/v1/system-information", ct);

        /// <summary>Fetches the REST API root overview (top-level navigation links).</summary>
        public Task<ApiOverview> GetOverviewAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<ApiOverview>(_client.Service, "/api/rest/v1", ct);

        /// <summary>Fetches the channel permissions of one user.</summary>
        public Task<UserChannelsPermissions> GetUserChannelPermissionsAsync(string userUuid, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(userUuid);
            return FacadePlumbing.GetAsync<UserChannelsPermissions>(_client.Service, $"/api/rest/v1/permissions/{Uri.EscapeDataString(userUuid)}/channels", ct);
        }

        /// <summary>Fetches the locale permissions of one user.</summary>
        public Task<UserLocalesPermissions> GetUserLocalePermissionsAsync(string userUuid, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(userUuid);
            return FacadePlumbing.GetAsync<UserLocalesPermissions>(_client.Service, $"/api/rest/v1/permissions/{Uri.EscapeDataString(userUuid)}/locales", ct);
        }
    }
}
