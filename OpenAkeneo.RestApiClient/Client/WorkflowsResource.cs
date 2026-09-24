using System.Text.Json;
using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    /// <summary>Workflows (Enterprise feature): definitions, step assignees, tasks, and executions.</summary>
    public sealed class WorkflowsResource
    {
        private const string Path = "/api/rest/v1/workflows";

        private readonly AkeneoClient _client;

        internal WorkflowsResource(AkeneoClient client)
        {
            _client = client;
            Tasks = new WorkflowTasksResource(client);
        }

        /// <summary>Workflow tasks (list, complete/approve/reject).</summary>
        public WorkflowTasksResource Tasks { get; }

        /// <summary>A handle on one workflow by its UUID.</summary>
        public WorkflowHandle this[string uuid]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(uuid);
                return new WorkflowHandle(_client, uuid);
            }
        }

        /// <summary>The assignees of one workflow step.</summary>
        public WorkflowStepAssigneesAccessor StepAssignees(string stepUuid)
        {
            ArgumentException.ThrowIfNullOrEmpty(stepUuid);
            return new WorkflowStepAssigneesAccessor(_client, stepUuid);
        }

        /// <summary>Returns one page of workflows; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<Workflow>> ListAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters.Remove("with_count");
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<Workflow>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all workflows lazily across all pages.</summary>
        public IAsyncEnumerable<Workflow> StreamAsync(ListQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new ListQuery()).ToParameters();
            parameters.Remove("with_count");
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<Workflow>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>
        /// Starts workflow executions for products and/or product models (≤100 per HTTP call;
        /// larger inputs are chunked). Build items with
        /// <see cref="WorkflowExecutionRequest.ForProduct"/> / <see cref="WorkflowExecutionRequest.ForProductModel"/>.
        /// </summary>
        /// <returns>The raw JSON response bodies (one per chunk; 201 full success, 207 partial).</returns>
        public async Task<List<string>> StartExecutionsAsync(IEnumerable<WorkflowExecutionRequest> requests, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(requests);
            const string url = Path + "/executions";
            var responses = new List<string>();
            foreach (var chunk in requests.Chunk(100))
                responses.Add(await _client.Service.HttpPostAsync(url, JsonSerializer.Serialize(chunk), ct).ConfigureAwait(false));
            return responses;
        }
    }

    /// <summary>One workflow by UUID.</summary>
    public readonly struct WorkflowHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _uuid;

        internal WorkflowHandle(AkeneoClient client, string uuid)
        {
            _client = client;
            _uuid = uuid;
        }

        private string Url => $"/api/rest/v1/workflows/{Uri.EscapeDataString(_uuid)}";

        /// <summary>Fetches the workflow; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<Workflow> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<Workflow>(_client.Service, Url, ct);

        /// <summary>Fetches the workflow, or <c>null</c> when it does not exist.</summary>
        public Task<Workflow?> GetOrDefaultAsync(CancellationToken ct = default)
            => FacadePlumbing.GetOrDefaultAsync<Workflow>(_client.Service, Url, ct);
    }

    /// <summary>The assignees of one workflow step.</summary>
    public readonly struct WorkflowStepAssigneesAccessor
    {
        private readonly AkeneoClient _client;
        private readonly string _stepUuid;

        internal WorkflowStepAssigneesAccessor(AkeneoClient client, string stepUuid)
        {
            _client = client;
            _stepUuid = stepUuid;
        }

        private string Path => $"/api/rest/v1/workflows/steps/{Uri.EscapeDataString(_stepUuid)}/assignees";

        /// <summary>Returns one page of assignees; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<WorkflowStepAssignee>> ListAsync(int pageSize = 100, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(1, pageSize);
            var parameters = new Dictionary<string, string> { ["page"] = "1", ["limit"] = pageSize.ToString() };
            return FacadePlumbing.GetPageAsync<WorkflowStepAssignee>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all assignees lazily across all pages.</summary>
        public IAsyncEnumerable<WorkflowStepAssignee> StreamAsync(CancellationToken ct = default)
        {
            var parameters = new Dictionary<string, string> { ["page"] = "1", ["limit"] = "100" };
            return FacadePlumbing.StreamAsync<WorkflowStepAssignee>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }
    }

    /// <summary>Workflow tasks: listing and the three task actions.</summary>
    public sealed class WorkflowTasksResource
    {
        private const string Path = "/api/rest/v1/workflows/tasks";

        private readonly AkeneoClient _client;

        internal WorkflowTasksResource(AkeneoClient client) => _client = client;

        /// <summary>A handle on one task by its UUID.</summary>
        public WorkflowTaskHandle this[string uuid]
        {
            get
            {
                ArgumentException.ThrowIfNullOrEmpty(uuid);
                return new WorkflowTaskHandle(_client, uuid);
            }
        }

        /// <summary>Returns one page of tasks; continue with <see cref="Page{T}.GetNextAsync"/>.</summary>
        public Task<Page<WorkflowTask>> ListAsync(WorkflowTaskQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new WorkflowTaskQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.GetPageAsync<WorkflowTask>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }

        /// <summary>Streams all matching tasks lazily across all pages.</summary>
        public IAsyncEnumerable<WorkflowTask> StreamAsync(WorkflowTaskQuery? query = null, CancellationToken ct = default)
        {
            var parameters = (query ?? new WorkflowTaskQuery()).ToParameters();
            parameters["page"] = "1";
            return FacadePlumbing.StreamAsync<WorkflowTask>(_client.Service, Path, parameters, PaginationStrategy.PageNumber, ct);
        }
    }

    /// <summary>One workflow task: fetch and the complete/approve/reject actions.</summary>
    public readonly struct WorkflowTaskHandle
    {
        private readonly AkeneoClient _client;
        private readonly string _uuid;

        internal WorkflowTaskHandle(AkeneoClient client, string uuid)
        {
            _client = client;
            _uuid = uuid;
        }

        private string Url => $"/api/rest/v1/workflows/tasks/{Uri.EscapeDataString(_uuid)}";

        /// <summary>Fetches the task; throws <see cref="AkeneoApiException"/> (incl. 404).</summary>
        public Task<WorkflowTask> GetAsync(CancellationToken ct = default)
            => FacadePlumbing.GetAsync<WorkflowTask>(_client.Service, Url, ct);

        /// <summary>Marks an enrichment task as completed.</summary>
        public Task CompleteAsync(CancellationToken ct = default)
            => _client.Service.HttpPatchAsync(Url, """{"status":"completed"}""", ct);

        /// <summary>Approves a review task.</summary>
        public Task ApproveAsync(CancellationToken ct = default)
            => _client.Service.HttpPatchAsync(Url, """{"status":"approved"}""", ct);

        /// <summary>Rejects a review task, sending it back to an earlier workflow step.</summary>
        /// <param name="sendBackToStepUuid">UUID of the step the task is returned to.</param>
        /// <param name="rejectedAttributesJson">Optional JSON object detailing rejected attributes (per-attribute comment/locale/scope).</param>
        /// <param name="ct">Cancellation token.</param>
        public Task RejectAsync(string sendBackToStepUuid, string? rejectedAttributesJson = null, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(sendBackToStepUuid);
            var body = new Dictionary<string, object>
            {
                ["status"] = "rejected",
                ["send_back_to_step_uuid"] = sendBackToStepUuid
            };
            if (!string.IsNullOrEmpty(rejectedAttributesJson))
                body["rejected_attributes"] = JsonSerializer.Deserialize<JsonElement>(rejectedAttributesJson);
            return _client.Service.HttpPatchAsync(Url, JsonSerializer.Serialize(body), ct);
        }
    }
}
