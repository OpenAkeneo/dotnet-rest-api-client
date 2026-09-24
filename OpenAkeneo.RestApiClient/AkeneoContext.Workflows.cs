using OpenAkeneo.RestApiClient.Models;

namespace OpenAkeneo.RestApiClient
{
    public partial class AkeneoContext
    {

        #region Workflows

        /// <summary>
        /// Streams all workflows, following HAL pagination automatically.
        /// Note: Workflows are an optional Akeneo Enterprise feature. The endpoint may not respond
        /// if the feature is disabled; apply a caller-side timeout when consuming this stream.
        /// </summary>
        /// <param name="ct">Cancellation token. Pass a <see cref="CancellationTokenSource"/> with a timeout
        /// to guard against endpoints that hang instead of returning an error.</param>
        public IAsyncEnumerable<Workflow> StreamWorkflowsAsync(CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<Workflow>(_service, "/api/rest/v1/workflows", PageOnlyQuery(), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all workflows as a materialised list.</summary>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="Workflow"/> objects.</returns>
        public Task<List<Workflow>> GetWorkflowListFullAsync(CancellationToken ct = default)
            => StreamWorkflowsAsync(ct).ToListAsync(ct);

        /// <summary>Returns a single page of workflows.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="WorkflowList"/> with HAL navigation links.</returns>
        public Task<WorkflowList> GetWorkflowListAsync(int page = 1, int limit = 100, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetWorkflowListAsync(PageOnlyQuery(page, limit), ct);
        }

        /// <summary>Returns a workflow page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="WorkflowList"/> with HAL navigation links.</returns>
        public async Task<WorkflowList> GetWorkflowListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/workflows";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<Workflow>(responseString, url);

            return new WorkflowList { Links = links, Workflows = items };
        }

        /// <summary>Returns a single workflow by its UUID.</summary>
        /// <param name="uuid">The workflow UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="Workflow"/>.</returns>
        public Task<Workflow> GetWorkflowAsync(string uuid, CancellationToken ct = default)
            => Client.Workflows[uuid].GetAsync(ct);

        #endregion


        #region Workflow step assignees

        /// <summary>Streams all assignees for a given workflow step, following HAL pagination automatically.</summary>
        /// <param name="stepUuid">The workflow step UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<WorkflowStepAssignee> StreamWorkflowStepAssigneesAsync(string stepUuid, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<WorkflowStepAssignee>(_service,
                $"/api/rest/v1/workflows/steps/{Uri.EscapeDataString(stepUuid)}/assignees",
                PageOnlyQuery(), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all assignees for a workflow step as a materialised list.</summary>
        /// <param name="stepUuid">The workflow step UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="WorkflowStepAssignee"/> objects.</returns>
        public Task<List<WorkflowStepAssignee>> GetWorkflowStepAssigneeListFullAsync(string stepUuid, CancellationToken ct = default)
            => StreamWorkflowStepAssigneesAsync(stepUuid, ct).ToListAsync(ct);

        /// <summary>Returns a single page of assignees for a workflow step.</summary>
        /// <param name="stepUuid">The workflow step UUID.</param>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="WorkflowStepAssigneeList"/> with HAL navigation links.</returns>
        public Task<WorkflowStepAssigneeList> GetWorkflowStepAssigneeListAsync(string stepUuid, int page = 1, int limit = 100, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetWorkflowStepAssigneeListAsync(stepUuid, PageOnlyQuery(page, limit), ct);
        }

        /// <summary>Returns a workflow step assignee page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="stepUuid">The workflow step UUID.</param>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="WorkflowStepAssigneeList"/> with HAL navigation links.</returns>
        public async Task<WorkflowStepAssigneeList> GetWorkflowStepAssigneeListAsync(string stepUuid, Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/workflows/steps/{Uri.EscapeDataString(stepUuid)}/assignees";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<WorkflowStepAssignee>(responseString, url);

            return new WorkflowStepAssigneeList { Links = links, Assignees = items };
        }

        #endregion


        #region Workflow tasks

        /// <summary>Streams all workflow tasks, following HAL pagination automatically.</summary>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withAttributes">When <c>true</c>, includes attribute values in the response.</param>
        /// <param name="ct">Cancellation token.</param>
        public IAsyncEnumerable<WorkflowTask> StreamWorkflowTasksAsync(string? search = null, bool withAttributes = false, CancellationToken ct = default)
            => FacadePlumbing.StreamAsync<WorkflowTask>(_service, "/api/rest/v1/workflows/tasks",
                WorkflowTaskQueryParams(search, withAttributes), PaginationStrategy.PageNumber, ct);

        /// <summary>Returns all workflow tasks as a materialised list.</summary>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withAttributes">When <c>true</c>, includes attribute values in the response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A list of all <see cref="WorkflowTask"/> objects.</returns>
        public Task<List<WorkflowTask>> GetWorkflowTaskListFullAsync(string? search = null, bool withAttributes = false, CancellationToken ct = default)
            => StreamWorkflowTasksAsync(search, withAttributes, ct).ToListAsync(ct);

        /// <summary>Returns a single page of workflow tasks.</summary>
        /// <param name="page">1-based page number.</param>
        /// <param name="limit">Items per page (1–100).</param>
        /// <param name="search">Optional JSON-encoded search filter.</param>
        /// <param name="withAttributes">When <c>true</c>, includes attribute values in the response.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="WorkflowTaskList"/> with HAL navigation links.</returns>
        public Task<WorkflowTaskList> GetWorkflowTaskListAsync(int page = 1, int limit = 100, string? search = null, bool withAttributes = false, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidatePagination(page, limit);
            return GetWorkflowTaskListAsync(WorkflowTaskQueryParams(search, withAttributes, page, limit), ct);
        }

        /// <summary>Returns a workflow task page using an arbitrary set of pre-built query parameters.</summary>
        /// <param name="queryParameters">Raw query-string key/value pairs sent to the Akeneo API.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A paginated <see cref="WorkflowTaskList"/> with HAL navigation links.</returns>
        public async Task<WorkflowTaskList> GetWorkflowTaskListAsync(Dictionary<string, string> queryParameters, CancellationToken ct = default)
        {
            AkeneoContextHelpers.ValidateRawQueryPagination(queryParameters);

            var url = $"/api/rest/v1/workflows/tasks";
            url += AkeneoContextHelpers.BuildQueryString(queryParameters);

            var responseString = await _service.HttpGetAsync(url, ct).ConfigureAwait(false);
            var (links, items) = AkeneoContextHelpers.ParseHalResponse<WorkflowTask>(responseString, url);

            return new WorkflowTaskList { Links = links, Tasks = items };
        }

        /// <summary>Returns a single workflow task by its UUID.</summary>
        /// <param name="uuid">The workflow task UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The matching <see cref="WorkflowTask"/>.</returns>
        public Task<WorkflowTask> GetWorkflowTaskAsync(string uuid, CancellationToken ct = default)
            => Client.Workflows.Tasks[uuid].GetAsync(ct);

        /// <summary>
        /// Starts workflow executions for products and/or product models (max 100 per call;
        /// larger inputs are chunked transparently). Build items with
        /// <see cref="WorkflowExecutionRequest.ForProduct"/> / <see cref="WorkflowExecutionRequest.ForProductModel"/>.
        /// </summary>
        /// <param name="requests">The executions to start.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The raw JSON response bodies (one per chunk; 201 on full success, 207 on partial).</returns>
        public Task<List<string>> StartWorkflowExecutionsAsync(IEnumerable<WorkflowExecutionRequest> requests, CancellationToken ct = default)
            => Client.Workflows.StartExecutionsAsync(requests, ct);

        /// <summary>Marks an enrichment task as completed.</summary>
        /// <param name="taskUuid">The workflow task UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task CompleteWorkflowTaskAsync(string taskUuid, CancellationToken ct = default)
            => Client.Workflows.Tasks[taskUuid].CompleteAsync(ct);

        /// <summary>Approves a review task.</summary>
        /// <param name="taskUuid">The workflow task UUID.</param>
        /// <param name="ct">Cancellation token.</param>
        public Task ApproveWorkflowTaskAsync(string taskUuid, CancellationToken ct = default)
            => Client.Workflows.Tasks[taskUuid].ApproveAsync(ct);

        /// <summary>Rejects a review task, sending it back to an earlier workflow step.</summary>
        /// <param name="taskUuid">The workflow task UUID.</param>
        /// <param name="sendBackToStepUuid">UUID of the step the task is returned to.</param>
        /// <param name="rejectedAttributesJson">Optional JSON object detailing the rejected attributes
        /// (per-attribute comment/locale/scope — see the Akeneo API reference for the shape).</param>
        /// <param name="ct">Cancellation token.</param>
        public Task RejectWorkflowTaskAsync(string taskUuid, string sendBackToStepUuid, string? rejectedAttributesJson = null, CancellationToken ct = default)
            => Client.Workflows.Tasks[taskUuid].RejectAsync(sendBackToStepUuid, rejectedAttributesJson, ct);

        private static Dictionary<string, string> WorkflowTaskQueryParams(string? search, bool withAttributes, int page = 1, int limit = 100)
        {
            var query = PageOnlyQuery(page, limit);
            if (!string.IsNullOrEmpty(search))
                query["search"] = search;
            query["with_attributes"] = withAttributes ? "true" : "false";
            return query;
        }

        #endregion


    }
}
